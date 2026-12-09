using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Shiori.Editor.Tests
{
    /// <summary>
    /// Edits made in the editor live in memory until Unity writes them, and git sees only the files.
    /// Change events are published on a later editor update, so the tests yield.
    /// </summary>
    public class UnsavedEditsTests
    {
        private string _path;
        private AnimationClip _clip;

        [SetUp]
        public void SetUp()
        {
            _path = "Assets/ShioriUnsavedEditsTest-" + System.Guid.NewGuid().ToString("N") + ".anim";
            _clip = new AnimationClip();
            AssetDatabase.CreateAsset(_clip, _path);
            AssetDatabase.SaveAssets();
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(_path);
        }

        private IEnumerator EditClipThroughUndo()
        {
            Undo.RecordObject(_clip, "Shiori test edit");
            _clip.frameRate = _clip.frameRate + 1;
            Undo.FlushUndoRecordObjects();
            for (var frame = 0; frame < 30 && !UnsavedEdits.AssetPaths().Contains(_path); frame++)
            {
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator AnAssetEditedInTheEditor_IsListedUntilUnityWritesIt()
        {
            yield return EditClipThroughUndo();
            Assert.That(UnsavedEdits.AssetPaths(), Does.Contain(_path));

            AssetDatabase.SaveAssets();
            Assert.That(UnsavedEdits.AssetPaths(), Does.Not.Contain(_path));
        }

        [UnityTest]
        public IEnumerator AnAssetOnlyCreated_IsNotListed()
        {
            yield return null;
            yield return null;
            Assert.That(UnsavedEdits.AssetPaths(), Does.Not.Contain(_path));
        }

        [UnityTest]
        public IEnumerator AnEditedAsset_RaisesChanged()
        {
            var raised = false;
            System.Action onChanged = () => raised = true;
            UnsavedEdits.Changed += onChanged;
            try
            {
                yield return EditClipThroughUndo();
                Assert.That(raised, Is.True);
            }
            finally
            {
                UnsavedEdits.Changed -= onChanged;
            }
        }

        [TestCase(UiMode.Simple)]
        [TestCase(UiMode.Detail)]
        public void EveryMode_HasAJapaneseNotice(UiMode mode)
        {
            var key = ShioriWindow.UnsavedNoticeKey(mode);
            Assert.That(key, Is.Not.Empty);
            Assert.That(L10n.JapaneseTable.ContainsKey(key), Is.True, key);
        }
    }
}
