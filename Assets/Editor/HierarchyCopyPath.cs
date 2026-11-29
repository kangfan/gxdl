using UnityEditor;
using UnityEngine;

namespace Gxdl.EditorTools
{
    public static class HierarchyCopyPath
    {
        // Priority 10 also exposes GameObject commands in the Hierarchy context menu.
        [MenuItem("GameObject/CopyPath", false, 10)]
        static void CopyPath(MenuCommand command)
        {
            var target = Target(command);
            if (!target) return;
            var path = target.name;
            for (var parent = target.transform.parent; parent != null; parent = parent.parent)
                path = parent.name + "/" + path;
            EditorGUIUtility.systemCopyBuffer = path;
        }

        [MenuItem("GameObject/CopyPath", true, 10)]
        static bool ValidateCopyPath(MenuCommand command) => Target(command) != null;

        static GameObject Target(MenuCommand command)
        {
            var target = command.context as GameObject;
            if (!target && command.context == null) target = Selection.activeGameObject;
            return target && target.scene.IsValid() && !EditorUtility.IsPersistent(target) ? target : null;
        }
    }
}
