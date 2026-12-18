using System.Collections.Generic;
using Blocks.Gameplay.Core;
using NUnit.Framework;
using UnityEngine;

namespace OpticalShop.Adapters.Tests
{
    public class PlayerInputLockingTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();
        }

        private (GameObject go, CPlayerController player, CCameraController camera,
            Vector2Event moveEvent, Vector2Event lookEvent, GameEvent jumpEvent, BoolEvent sprintEvent)
            CreatePlayerFixture()
        {
            var go = new GameObject("PlayerInputLockingTest");
            _createdObjects.Add(go);

            var cameraTarget = new GameObject("CameraTarget");
            cameraTarget.transform.SetParent(go.transform);
            _createdObjects.Add(cameraTarget);

            var player = go.AddComponent<CPlayerController>();

            var moveEvent = ScriptableObject.CreateInstance<Vector2Event>();
            var lookEvent = ScriptableObject.CreateInstance<Vector2Event>();
            var jumpEvent = ScriptableObject.CreateInstance<GameEvent>();
            var sprintEvent = ScriptableObject.CreateInstance<BoolEvent>();
            _createdObjects.Add(moveEvent);
            _createdObjects.Add(lookEvent);
            _createdObjects.Add(jumpEvent);
            _createdObjects.Add(sprintEvent);

            player.Grounded = true;
            player.ConfigureInputEvents(moveEvent, lookEvent, jumpEvent, sprintEvent, cameraTarget);
            var camera = go.GetComponent<CCameraController>();
            Assert.IsNotNull(camera);
            return (go, player, camera, moveEvent, lookEvent, jumpEvent, sprintEvent);
        }

        [Test]
        public void Given_PlayerControllerWithEvents_When_SetInputEnabledFalse_Then_DisablesMoveJumpSprintAndLookAndClearsBufferedInput()
        {
            var (_, player, camera, moveEvent, lookEvent, jumpEvent, sprintEvent) = CreatePlayerFixture();

            Assert.IsTrue(player.IsInputEnabled);
            Assert.IsTrue(camera.IsInputEnabled);

            moveEvent.Raise(new Vector2(0.5f, 1.0f));
            sprintEvent.Raise(true);
            jumpEvent.Raise();
            lookEvent.Raise(new Vector2(12f, -4f));

            Assert.AreEqual(new Vector2(0.5f, 1.0f), player.CurrentMoveInput);
            Assert.IsTrue(player.IsSprinting);
            Assert.IsTrue(player.IsJumpRequested);
            float yawAfterLook = camera.CurrentYaw;
            float pitchAfterLook = camera.CurrentPitch;
            Assert.Greater(yawAfterLook, 0f);
            Assert.Greater(pitchAfterLook, 0f);

            player.SetInputEnabled(false);

            Assert.IsFalse(player.IsInputEnabled);
            Assert.IsFalse(camera.IsInputEnabled);
            Assert.AreEqual(Vector2.zero, player.CurrentMoveInput);
            Assert.IsFalse(player.IsSprinting);
            Assert.IsFalse(player.IsJumpRequested);

            moveEvent.Raise(new Vector2(-1f, -1f));
            sprintEvent.Raise(true);
            jumpEvent.Raise();
            lookEvent.Raise(new Vector2(45f, 20f));

            Assert.AreEqual(Vector2.zero, player.CurrentMoveInput);
            Assert.IsFalse(player.IsSprinting);
            Assert.IsFalse(player.IsJumpRequested);
            Assert.AreEqual(yawAfterLook, camera.CurrentYaw, 0.0001f);
            Assert.AreEqual(pitchAfterLook, camera.CurrentPitch, 0.0001f);
        }

        [Test]
        public void Given_DisabledPlayerController_When_SetInputEnabledTrue_Then_ReEnablesAllControlsCleanlyWithoutStaleState()
        {
            var (_, player, camera, moveEvent, lookEvent, jumpEvent, sprintEvent) = CreatePlayerFixture();

            player.SetInputEnabled(false);
            player.SetInputEnabled(false); // idempotent repeated disable

            moveEvent.Raise(new Vector2(0.75f, 0.25f));
            sprintEvent.Raise(true);
            jumpEvent.Raise();
            float yawBeforeReenable = camera.CurrentYaw;
            float pitchBeforeReenable = camera.CurrentPitch;
            lookEvent.Raise(new Vector2(18f, -9f));

            Assert.AreEqual(Vector2.zero, player.CurrentMoveInput);
            Assert.IsFalse(player.IsSprinting);
            Assert.IsFalse(player.IsJumpRequested);
            Assert.AreEqual(yawBeforeReenable, camera.CurrentYaw, 0.0001f);
            Assert.AreEqual(pitchBeforeReenable, camera.CurrentPitch, 0.0001f);

            player.SetInputEnabled(true);
            player.SetInputEnabled(true); // idempotent repeated enable

            Assert.IsTrue(player.IsInputEnabled);
            Assert.IsTrue(camera.IsInputEnabled);
            Assert.AreEqual(Vector2.zero, player.CurrentMoveInput);
            Assert.IsFalse(player.IsSprinting);
            Assert.IsFalse(player.IsJumpRequested);

            moveEvent.Raise(new Vector2(0f, 1f));
            sprintEvent.Raise(true);
            jumpEvent.Raise();
            lookEvent.Raise(new Vector2(10f, -5f));

            Assert.AreEqual(new Vector2(0f, 1f), player.CurrentMoveInput);
            Assert.IsTrue(player.IsSprinting);
            Assert.IsTrue(player.IsJumpRequested);
            Assert.Greater(camera.CurrentYaw, yawBeforeReenable);
            Assert.Greater(camera.CurrentPitch, pitchBeforeReenable);
        }

        [Test]
        public void Given_InactivePlayerController_When_SetInputEnabledTrue_Then_DoesNotRegisterListenersWhileInactive()
        {
            var (go, player, camera, moveEvent, lookEvent, jumpEvent, sprintEvent) = CreatePlayerFixture();

            player.SetInputEnabled(false);
            go.SetActive(false);
            player.SetInputEnabled(true);

            float yawBefore = camera.CurrentYaw;
            float pitchBefore = camera.CurrentPitch;

            moveEvent.Raise(new Vector2(1f, 1f));
            sprintEvent.Raise(true);
            jumpEvent.Raise();
            lookEvent.Raise(new Vector2(15f, -6f));

            Assert.AreEqual(Vector2.zero, player.CurrentMoveInput);
            Assert.IsFalse(player.IsSprinting);
            Assert.IsFalse(player.IsJumpRequested);
            Assert.AreEqual(yawBefore, camera.CurrentYaw, 0.0001f);
            Assert.AreEqual(pitchBefore, camera.CurrentPitch, 0.0001f);
        }
    }
}
