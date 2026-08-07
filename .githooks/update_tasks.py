import subprocess
import json
import os
import urllib.request
import re
import argparse

OLLAMA_MODEL = "qwen3.6:35b-a3b"
OLLAMA_URL = "http://localhost:11434/api/generate"
REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))

# ------------------------------------------------------------------
# Valid statuses and their allowed forward transitions
# A task can only advance forward, unless the commit contains a REVERT keyword.
# ------------------------------------------------------------------
STATUSES = ["todo", "in_progress", "in_review", "completed"]
STATUS_SYMBOLS = {
    "todo":        "[ ]",
    "in_progress": "[-]",
    "in_review":   "[?]",
    "completed":   "[x]",
}
# Keywords in the commit MESSAGE that can force a specific status
COMMIT_KEYWORDS = {
    "WIP":    "in_progress",
    "REVIEW": "in_review",
    "DONE":   "completed",
    "REVERT": "todo",
    # NOTE: FIX is intentionally NOT here. (    "FIX":    "in_progress")
    # Fix commits are maintenance — let the LLM decide status semantically.
    # REVERT is the ONLY keyword that allows backward transitions.
}


def get_path(filename):
    return os.path.join(REPO_ROOT, filename)


def run_git_command(cmd):
    try:
        return subprocess.check_output(cmd, stderr=subprocess.STDOUT).decode("utf-8", errors="ignore").strip()
    except subprocess.CalledProcessError:
        return ""


def load_json(path, default):
    if os.path.exists(path):
        with open(path, "r", encoding="utf-8") as f:
            try:
                return json.load(f)
            except ValueError:
                return default
    return default


def save_json(path, data):
    with open(path, "w", encoding="utf-8") as f:
        json.dump(data, f, indent=4, ensure_ascii=False)


def initialize_state(index_data):
    """Creates a fresh tracking state from the task index with the new status schema."""
    state = {}
    for phase, tasks in index_data.items():
        state[phase] = {}
        for task_id, task_info in tasks.items():
            title = task_info.get("title", task_id)
            state[phase][title] = {
                "status": "todo",
                "last_commit": None,
                "subtasks": []
            }
    return state


def migrate_state(state_data):
    """Migrates old boolean-based state to new status-string schema (idempotent)."""
    for phase, tasks in state_data.items():
        for task_name, task_details in tasks.items():
            # Migrate main task field
            if "completed" in task_details and "status" not in task_details:
                task_details["status"] = "completed" if task_details.pop("completed") else "todo"
            if "last_commit" not in task_details:
                task_details["last_commit"] = None
            # Migrate subtasks
            for sub in task_details.get("subtasks", []):
                if "completed" in sub and "status" not in sub:
                    sub["status"] = "completed" if sub.pop("completed") else "todo"
    return state_data


def render_markdown(state_data, out_path):
    """Deterministically builds TASKS.md from the JSON state using ClickUp-style status symbols."""
    md_lines = ["# 📋 Project Task List\n"]
    for phase, tasks in state_data.items():
        md_lines.append(f"## {phase}")
        for task_name, task_details in tasks.items():
            status = task_details.get("status", "todo")
            symbol = STATUS_SYMBOLS.get(status, "[ ]")
            last = task_details.get("last_commit")
            last_str = f" *(last: {last[:7]})*" if last else ""
            md_lines.append(f"- {symbol} **{task_name}**{last_str}")

            for sub in task_details.get("subtasks", []):
                sub_status = sub.get("status", "todo")
                sub_symbol = STATUS_SYMBOLS.get(sub_status, "[ ]")
                md_lines.append(f"  - {sub_symbol} {sub['name']}")
        md_lines.append("")

    with open(out_path, "w", encoding="utf-8") as f:
        f.write("\n".join(md_lines))


def get_commit_patch(commit_hash):
    """Retrieves the full commit patch including message and diff."""
    return run_git_command(["git", "show", "--format=medium", "--patch", commit_hash])


def get_commit_message(commit_hash):
    """Retrieves only the commit message subject line."""
    return run_git_command(["git", "show", "-s", "--format=%s", commit_hash])


def get_last_n_commits(n):
    """Retrieves the last N commits in chronological order (oldest first)."""
    output = run_git_command(["git", "log", f"-{n}", "--reverse", "--format=%H"])
    if not output:
        return []
    return output.splitlines()


def call_ollama(prompt):
    """Sends a prompt to the local Ollama instance and returns the raw response string."""
    payload = json.dumps({
        "model": OLLAMA_MODEL,
        "prompt": prompt,
        "stream": False,
        "options": {"temperature": 0.0}
    }).encode("utf-8")
    req = urllib.request.Request(OLLAMA_URL, data=payload, headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=300) as response:
        res = json.loads(response.read().decode("utf-8"))
        output = res.get("response", "").strip()
        # Strip markdown code fences if the model wraps its JSON anyway
        output = re.sub(r"^```(?:json)?\s*|\s*```$", "", output, flags=re.MULTILINE).strip()
        return output


def parse_json_response(raw):
    """Attempts to parse JSON from the raw LLM response, with a fallback."""
    try:
        return json.loads(raw)
    except json.JSONDecodeError:
        # Try to extract first {...} or [...] block
        match = re.search(r"(\{[\s\S]*\}|\[[\s\S]*\])", raw)
        if match:
            try:
                return json.loads(match.group(1))
            except json.JSONDecodeError:
                pass
    return None


def extract_keyword_status(commit_message):
    """Returns a forced status if the commit message contains a known keyword, else None."""
    msg_upper = commit_message.upper()
    for keyword, status in COMMIT_KEYWORDS.items():
        if keyword in msg_upper:
            return status
    return None


def is_valid_transition(current_status, new_status, keyword_status):
    """
    Enforces forward-only state transitions.
    A backward transition is ONLY allowed when keyword_status == 'todo'
    (i.e., the commit message explicitly contained 'REVERT').
    No other keyword can cause a regression.
    """
    if new_status not in STATUSES:
        return False
    current_idx = STATUSES.index(current_status) if current_status in STATUSES else 0
    new_idx = STATUSES.index(new_status)

    if new_idx >= current_idx:
        return True  # Forward or same — always allowed
    # Backward transition: only allowed via explicit REVERT keyword
    return keyword_status == "todo"


# ------------------------------------------------------------------
# PASS 1 — Task Identification
# ------------------------------------------------------------------
def pass1_identify_tasks(commit_patch, task_index):
    """
    Asks the LLM which tasks from the index were touched by this commit.
    Returns a list of {phase, task, confidence} dicts.
    """
    prompt = f"""You are an automated Git Secretary analyzing a commit patch.
Your ONLY job in this step is to identify which tasks from the task index were modified.

Task Index (with descriptions and keywords):
{json.dumps(task_index, indent=2)}

Commit Patch:
{commit_patch}

INSTRUCTIONS:
1. Look at the file paths changed, class/method names, and logic in the patch.
2. Match them against the task descriptions and keywords.
3. Score each relevant task from 0.0 to 10.0 (confidence of match).
4. Include ONLY tasks with confidence >= 5.0.
5. Output ONLY a valid JSON array. No markdown, no explanation.

Schema:
[
  {{"phase": "Exact Phase Name", "task": "Exact Task Name", "confidence": 8.5}}
]
"""
    print("  [P1] Identifying touched tasks...")
    raw = call_ollama(prompt)
    result = parse_json_response(raw)
    if isinstance(result, list):
        return [m for m in result if m.get("confidence", 0) >= 5.0]
    return []


# ------------------------------------------------------------------
# PASS 2 — State Determination
# ------------------------------------------------------------------
def pass2_determine_states(commit_message, commit_patch, matched_tasks, task_index, current_state):
    """
    Asks the LLM to determine the new status for each matched task,
    using both the commit message and semantic code analysis.
    Returns a list of {phase, task, new_status, subtasks, reason} dicts.
    """
    # Build a compact view of only the matched tasks' current state and definitions
    matched_context = []
    for m in matched_tasks:
        phase = m["phase"]
        task = m["task"]
        current = current_state.get(phase, {}).get(task, {})
        definition = task_index.get(phase, {}).get(task, {})
        matched_context.append({
            "phase": phase,
            "task": task,
            "current_status": current.get("status", "todo"),
            "description": definition.get("description", ""),
            "keywords": definition.get("keywords", []),
        })

    prompt = f"""You are an automated Git Secretary. Your job is to determine the NEW STATUS of each matched task.

Commit Message: "{commit_message}"

Status Definitions:
- "todo"        — Not started. No meaningful implementation exists.
- "in_progress" — Work has begun but is incomplete. Partial implementation, scaffolding, or WIP commits.
- "in_review"   — Feature is functionally complete and being tested, reviewed, or polished.
- "completed"   — Feature is fully implemented, tested, and integrated. No remaining work expected.

Commit Message Keyword Hints (override semantics if present):
- WIP / FIX    → in_progress
- REVIEW       → in_review
- DONE         → completed
- REVERT       → todo

Matched Tasks (with current status and definition):
{json.dumps(matched_context, indent=2)}

Commit Patch (semantic code changes):
{commit_patch}

INSTRUCTIONS:
1. For each task, analyze the code changes semantically against the task description.
2. Respect the keyword hints from the commit message if present.
3. Determine the single most appropriate new_status.
4. Optionally suggest up to 3 subtask updates (name + new_status) if the diff clearly shows subtask-level granularity.
5. Output ONLY a valid JSON array. No markdown, no explanation.

Schema:
[
  {{
    "phase": "Exact Phase Name",
    "task": "Exact Task Name",
    "new_status": "in_progress",
    "reason": "Brief reason for this status",
    "subtask_updates": [
      {{"name": "Subtask description", "new_status": "completed"}}
    ]
  }}
]
"""
    print("  [P2] Determining task states...")
    raw = call_ollama(prompt)
    result = parse_json_response(raw)
    if isinstance(result, list):
        return result
    return []


# ------------------------------------------------------------------
# Commit Orchestrator
# ------------------------------------------------------------------
def process_commit(commit_hash, task_index, state_path):
    """Runs the two-pass analysis for a single commit and updates the task state."""
    task_state = load_json(state_path, default=None)
    if not task_state:
        task_state = initialize_state(task_index)
    else:
        task_state = migrate_state(task_state)

    print(f"\n>> Analyzing commit: {commit_hash[:7]}...")

    commit_message = get_commit_message(commit_hash)
    print(f"   Message: \"{commit_message}\"")

    commit_patch = get_commit_patch(commit_hash)
    if len(commit_patch) > 14000:
        commit_patch = commit_patch[:14000] + "\n... [TRUNCATED DUE TO LENGTH] ..."

    # PASS 1: Identify tasks
    try:
        matched_tasks = pass1_identify_tasks(commit_patch, task_index)
    except Exception as e:
        print(f"  [WARN] Pass 1 failed: {e}")
        return

    if not matched_tasks:
        print("  [INFO] Secretary: No tasks matched with sufficient confidence. Skipping.")
        return

    print(f"  [OK] Pass 1 matched {len(matched_tasks)} task(s): {[m['task'] for m in matched_tasks]}")

    # PASS 2: Determine states
    try:
        state_updates = pass2_determine_states(
            commit_message, commit_patch, matched_tasks, task_index, task_state
        )
    except Exception as e:
        print(f"  [WARN] Pass 2 failed: {e}")
        return

    # Extract any keyword-forced status from the commit message
    keyword_status = extract_keyword_status(commit_message)

    # Apply updates with safety guards
    updated = False
    for update in state_updates:
        phase = update.get("phase", "")
        task_name = update.get("task", "")
        new_status = update.get("new_status", "")
        reason = update.get("reason", "")
        subtask_updates = update.get("subtask_updates", [])

        # If commit message has a keyword, it overrides LLM state suggestion
        effective_status = keyword_status if keyword_status else new_status

        if phase not in task_state or task_name not in task_state[phase]:
            print(f"  [WARN] Unknown task '{task_name}' in '{phase}' - skipping.")
            continue

        task_ref = task_state[phase][task_name]
        current_status = task_ref.get("status", "todo")

        # Validate transition
        if not is_valid_transition(current_status, effective_status, keyword_status):
            print(f"  [BLOCKED] Backward transition for '{task_name}': {current_status} -> {effective_status} (use REVERT keyword to allow)")
            continue

        if effective_status != current_status:
            task_ref["status"] = effective_status
            task_ref["last_commit"] = commit_hash[:7]
            updated = True
            print(f"  [CHANGE] '{task_name}' {current_status} -> {effective_status}  ({reason})")
        else:
            print(f"  [SAME]   '{task_name}' unchanged at '{current_status}'  ({reason})")

        # Apply subtask updates
        for sub_update in subtask_updates:
            sub_name = sub_update.get("name", "")
            sub_new_status = sub_update.get("new_status", "todo")
            if not sub_name or sub_new_status not in STATUSES:
                continue

            # Find or create the subtask
            found = False
            for sub in task_ref["subtasks"]:
                if sub["name"].lower() == sub_name.lower():
                    old_sub_status = sub.get("status", "todo")
                    if is_valid_transition(old_sub_status, sub_new_status, keyword_status):
                        sub["status"] = sub_new_status
                        updated = True
                        print(f"    |- Subtask '{sub_name[:60]}': {old_sub_status} -> {sub_new_status}")
                    found = True
                    break

            if not found:
                task_ref["subtasks"].append({"name": sub_name, "status": sub_new_status})
                updated = True
                print(f"    |- New subtask '{sub_name[:60]}': {sub_new_status}")

    if updated:
        save_json(state_path, task_state)
        render_markdown(task_state, get_path("TASKS.md"))
        print(f"  [OK] Secretary: State saved and TASKS.md updated.")
    else:
        print("  [INFO] Secretary: No state changes to apply.")


def run():
    parser = argparse.ArgumentParser(description="Two-Pass Git Secretary Task Tracker")
    parser.add_argument("-n", "--commits", type=int, default=1,
                        help="Number of recent commits to process (default: 1)")
    parser.add_argument("--render-only", action="store_true",
                        help="Regenerate TASKS.md from current tasks_state.json without any LLM calls")
    args = parser.parse_args()

    task_index_path = get_path("tasks_index.json")
    task_index = load_json(task_index_path, default={})
    if not task_index:
        print(f"[ERROR] Secretary: Task index file missing or empty at '{task_index_path}'.")
        return

    state_path = get_path("tasks_state.json")

    if args.render_only:
        task_state = load_json(state_path, default={})
        if not task_state:
            task_state = initialize_state(task_index)
        else:
            task_state = migrate_state(task_state)
        render_markdown(task_state, get_path("TASKS.md"))
        print("[OK] Secretary: TASKS.md regenerated from current state.")
        return

    commits = get_last_n_commits(args.commits)
    if not commits:
        print("[ERROR] Secretary: No commits found.")
        return

    print(f"[START] Secretary: Starting two-pass analysis of {len(commits)} commit(s)...")

    for commit_hash in commits:
        process_commit(commit_hash, task_index, state_path)

    print("\n[DONE] Secretary: Batch processing complete.")


if __name__ == "__main__":
    run()