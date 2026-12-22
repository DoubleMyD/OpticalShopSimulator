using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Adapters.Rival;
using OpticalShop.Application.UI;
using UnityEngine;

namespace OpticalShop.Adapters.Tests
{
    [TestFixture]
    public class MorningRivalAttackAdapterTests
    {
        private readonly List<GameObject> _createdObjects = new List<GameObject>();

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

        [Test]
        public void Given_GraffitiDecalTarget_When_ActivatedAndScrubbed_Then_TogglesRendererColliderAndProgressVisuals()
        {
            var decalGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _createdObjects.Add(decalGo);
            decalGo.transform.localScale = Vector3.one;

            var renderer = decalGo.GetComponent<Renderer>();
            var collider = decalGo.GetComponent<Collider>();
            var target = decalGo.AddComponent<GraffitiDecalTarget>();
            target.Configure(decalIndex: 2, decalRenderer: renderer, interactionCollider: collider);

            target.SetDecalActive(false);
            Assert.IsFalse(target.IsDecalActive);
            Assert.IsFalse(renderer.enabled);
            Assert.IsFalse(collider.enabled);
            Assert.IsFalse(target.CanBeFocused(null));

            target.SetDecalActive(true);
            Assert.IsTrue(target.IsDecalActive);
            Assert.IsTrue(renderer.enabled);
            Assert.IsTrue(collider.enabled);
            Assert.IsTrue(target.CanBeFocused(null));
            Assert.IsFalse(target.CanInteract(null), "Graffiti scrubbing is driven by [Hold LMB], not [E] press.");
            Assert.AreEqual(UiStringKeys.PromptScrubGraffitiNeedSponge, target.InteractionPromptText);

            target.SetScrubProgress(0.5f);
            Assert.AreEqual(0.5f, target.ScrubProgress, 0.001f);
            Assert.Less(decalGo.transform.localScale.x, 1.0f, "Active scrub progress should visually shrink the decal.");

            target.SetDecalActive(false);
            Assert.AreEqual(0f, target.ScrubProgress, 0.001f);
            Assert.AreEqual(1.0f, decalGo.transform.localScale.x, 0.001f);
        }

        [Test]
        public void Given_SpongeBucketStationAndTool_When_DockedVsMisplaced_Then_YieldsFocusWhenDockedAndRecallsWhenFar()
        {
            var bucketGo = new GameObject("TestSpongeBucket");
            _createdObjects.Add(bucketGo);
            bucketGo.transform.position = Vector3.zero;

            var restAnchor = new GameObject("SpongeRestAnchor").transform;
            restAnchor.SetParent(bucketGo.transform, false);
            restAnchor.localPosition = new Vector3(0f, 0.4f, 0f);

            var highlight = new GameObject("HighlightRing");
            highlight.transform.SetParent(bucketGo.transform, false);
            highlight.SetActive(false);

            var spongeGo = new GameObject("TestCleaningSponge");
            _createdObjects.Add(spongeGo);
            spongeGo.transform.position = restAnchor.position;
            spongeGo.AddComponent<BoxCollider>();
            var rb = spongeGo.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            var spongeTool = spongeGo.AddComponent<CleaningSpongeTool>();

            var bucket = bucketGo.AddComponent<SpongeBucketStation>();
            bucket.Configure(spongeTool, restAnchor, highlight);

            // Sponge docked in bucket -> bucket yields focus so [F] grabs the sponge directly
            Assert.AreEqual(UiStringKeys.PromptPickUpSponge, spongeTool.InteractionPromptText);
            Assert.IsTrue(spongeTool.IsNearBucket);
            Assert.IsFalse(bucket.CanBeFocused(null));

            // Highlight ring toggles cleanly
            bucket.SetHighlightActive(true);
            Assert.IsTrue(bucket.IsHighlightActive);
            Assert.IsTrue(highlight.activeSelf);

            // Move sponge far away -> bucket becomes focusable with [E] to recall sponge
            spongeGo.transform.position = new Vector3(3.0f, 0.4f, 0f);
            Assert.IsFalse(spongeTool.IsNearBucket);
            Assert.IsTrue(bucket.CanBeFocused(null));
            Assert.IsTrue(bucket.CanInteract(null));
            Assert.AreEqual(UiStringKeys.PromptReturnSpongeToBucket, bucket.InteractionPromptText);

            bucket.Interact(null);
            Assert.IsTrue(spongeTool.IsNearBucket);
            Assert.AreEqual(restAnchor.position.x, spongeGo.transform.position.x, 0.01f);
            Assert.AreEqual(restAnchor.position.y, spongeGo.transform.position.y, 0.01f);
            Assert.IsTrue(rb.isKinematic);
            Assert.IsFalse(bucket.CanBeFocused(null));
        }

        [Test]
        public void Given_SidewalkPromoterController_When_StateUpdated_Then_TogglesVisualColliderAndFormatsSuperDealPrompt()
        {
            var promoterGo = new GameObject("TestSidewalkPromoter");
            _createdObjects.Add(promoterGo);

            var visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(promoterGo.transform, false);
            var col = promoterGo.AddComponent<CapsuleCollider>();

            var promoter = promoterGo.AddComponent<SidewalkPromoterController>();
            promoter.Configure(visualRoot, col, signPropTransform: null);

            promoter.SetPromoterState(visible: false, superDealCount: 0);
            Assert.IsFalse(promoter.IsPromoterVisible);
            Assert.IsFalse(visualRoot.activeSelf);
            Assert.IsFalse(col.enabled);
            Assert.IsFalse(promoter.CanBeFocused(null));

            promoter.SetPromoterState(visible: true, superDealCount: 2);
            Assert.IsTrue(promoter.IsPromoterVisible);
            Assert.IsTrue(visualRoot.activeSelf);
            Assert.IsTrue(col.enabled);
            Assert.IsTrue(promoter.CanBeFocused(null));
            Assert.IsFalse(promoter.CanInteract(null), "Sidewalk Promoter is informational only; dismissed via Laptop Hub or 3 Super Deals.");
            Assert.AreEqual(2, promoter.CurrentSuperDealCount);
            StringAssert.Contains("2/3", promoter.InteractionPromptText);
        }
    }
}
