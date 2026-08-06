import subprocess
import json
import os
import urllib.request
import difflib

OLLAMA_MODEL = "qwen2.5-coder:1.5b"
OLLAMA_URL = "http://localhost:11434/api/generate"
REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))


def get_path(filename):
    return os.path.join(REPO_ROOT, filename)

def get_latest_commit():
    return subprocess.check_output(["git", "log", "-1", "--pretty=%B"]).decode("utf-8").strip()

def load_file(path, default=""):
    return open(path, "r", encoding="utf-8").read() if os.path.exists(path) else default

def print_diff(old_text, new_text):
    old_lines = old_text.splitlines()
    new_lines = new_text.splitlines()
    
    diff = list(difflib.ndiff(old_lines, new_lines))
    
    print("\n--- 📋 TASKS.md Changes ---")
    has_changes = False
    for line in diff:
        if line.startswith("+ "):
            print(f"  \033[92m{line}\033[0m")  # Green text for additions
            has_changes = True
        elif line.startswith("- "):
            print(f"  \033[91m{line}\033[0m")  # Red text for removals
            has_changes = True
            
    if not has_changes:
        print("  (No structural changes detected in TASKS.md)")
    print("---------------------------\n")

def run():
    commit_msg = get_latest_commit()
    tasks_path = get_path("TASKS.md")
    tasks_md = load_file(tasks_path, default="# Project Task List\n\n- [ ] Phase 1: Core Framework")
    task_index = load_file(get_path("tasks_index.json"), default="{}")

    prompt = f"""You are an automated Git secretary. 
Task Reference Index: {task_index}

Current TASKS.md content:
{tasks_md}

Latest Commit Message: "{commit_msg}"

Instructions:
1. Determine if this commit completes or progresses any task in TASKS.md or task reference.
2. If the commit is minor, trivial, or unrelated to tasks, reply ONLY with: [IGNORE]
3. If relevant, output the FULL updated TASKS.md file:
   - Mark completed main tasks with `[x]`.
   - Add concise subtasks under main tasks if relevant (`  - [x]` for finished work, `  - [ ]` for implied next steps).
4. Do NOT output commentary, markdown code blocks, or preamble. Return ONLY "[IGNORE]" or the updated TASKS.md raw string.
"""

    payload = json.dumps({"model": OLLAMA_MODEL, "prompt": prompt, "stream": False}).encode("utf-8")
    req = urllib.request.Request(OLLAMA_URL, data=payload, headers={"Content-Type": "application/json"})

    try:
        with urllib.request.urlopen(req) as response:
            res = json.loads(response.read().decode("utf-8"))
            output = res.get("response", "").strip()

            if "[IGNORE]" in output or not output:
                print("🤖 Secretary: Commit classified as minor/irrelevant. Skipping task update.")
                return

            # Clean markdown wrappers if model accidentally adds them
            if output.startswith("```"):
                output = "\n".join(output.splitlines()[1:-1])

            # Print terminal diff before saving
            print_diff(tasks_md, output)

            with open(tasks_path, "w", encoding="utf-8") as f:
                f.write(output)
            print("🤖 Secretary: TASKS.md updated successfully.")
    except Exception as e:
        print(f"🤖 Secretary error: {e}")

if __name__ == "__main__":
    run()