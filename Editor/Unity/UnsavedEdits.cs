using System;
using System.Collections.Generic;
using UnityEditor;

namespace Shiori.Editor
{
    /// <summary>
    /// Tells whether Unity holds edits that are not on disk yet, so the window can say why they are
    /// missing from the change list: after Ctrl+S, users expect edits that may still be only in memory.
    /// Unity has no cheap query for dirty assets, so the assets edited through the editor are
    /// remembered from its change events and checked when asked.
    /// </summary>
    [InitializeOnLoad]
    internal static class UnsavedEdits
    {
        // Survives domain reloads, which keep the edits in memory.
        private const string TrackedKey = "Shiori.UnsavedEdits.TrackedGuids";

        /// <summary>Something was edited; the answer of <see cref="Any"/> may have changed.</summary>
        public static event Action Changed;

        static UnsavedEdits()
        {
            ObjectChangeEvents.changesPublished += OnChangesPublished;
        }

        /// <summary>Modified scenes that have a file, or assets edited in the editor and not yet written.</summary>
        public static bool Any()
        {
            return UnitySaver.DirtyScenesWithPath().Count > 0 || AssetPaths().Count > 0;
        }

        /// <summary>The edited assets that are still not written. Written or deleted ones are forgotten.</summary>
        public static List<string> AssetPaths()
        {
            var unsaved = new List<string>();
            var stillTracked = new List<string>();
            foreach (var guid in Tracked())
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path) || !AnyDirty(path)) continue;
                unsaved.Add(path);
                stillTracked.Add(guid);
            }
            SessionState.SetString(TrackedKey, string.Join(",", stillTracked));
            return unsaved;
        }

        private static bool AnyDirty(string path)
        {
            // A sub-asset (an animator state, say) can be dirty while the main asset is not.
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (obj != null && EditorUtility.IsDirty(obj)) return true;
            }
            return false;
        }

        private static List<string> Tracked()
        {
            var stored = SessionState.GetString(TrackedKey, string.Empty);
            return stored.Length == 0 ? new List<string>() : new List<string>(stored.Split(','));
        }

        private static void Track(string guid)
        {
            var tracked = Tracked();
            if (tracked.Contains(guid)) return;
            tracked.Add(guid);
            SessionState.SetString(TrackedKey, string.Join(",", tracked));
        }

        private static void OnChangesPublished(ref ObjectChangeEventStream stream)
        {
            for (var i = 0; i < stream.length; i++)
            {
                switch (stream.GetEventType(i))
                {
                    case ObjectChangeKind.ChangeAssetObjectProperties:
                        stream.GetChangeAssetObjectPropertiesEvent(i, out var changed);
                        Track(changed.guid.ToString());
                        break;
                    case ObjectChangeKind.CreateAssetObject:
                        stream.GetCreateAssetObjectEvent(i, out var created);
                        Track(created.guid.ToString());
                        break;
                }
            }
            Changed?.Invoke();
        }
    }
}
