using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using ValetNgebut.World;

namespace ValetNgebut.Editor
{
    [CustomEditor(typeof(PrefabRowAligner))]
    public class PrefabRowAlignerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            PrefabRowAligner aligner = (PrefabRowAligner)target;

            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            bool changed = EditorGUI.EndChangeCheck();

            EditorGUILayout.Space(8);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Spawn & Align Prefabs", GUILayout.Height(30)))
            {
                SpawnAndAlign(aligner);
            }
            if (GUILayout.Button("Align Existing Only", GUILayout.Height(30)))
            {
                AlignExisting(aligner);
            }
            EditorGUILayout.EndHorizontal();

            if (GUILayout.Button("Clear All Children", GUILayout.Height(24)))
            {
                ClearChildren(aligner);
            }

            if (changed && aligner.autoAlignOnValidate && !Application.isPlaying)
            {
                SpawnAndAlign(aligner);
            }
        }

        public static void SpawnAndAlign(PrefabRowAligner aligner)
        {
            if (aligner == null) return;
            if (aligner.prefab == null)
            {
                EditorUtility.DisplayDialog("Prefab Missing", "Assign a Prefab on PrefabRowAligner first.", "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Spawn & Align Prefabs");

            ClearChildren(aligner);

            int count = Mathf.Max(1, aligner.totalCount);
            Quaternion localRot = Quaternion.Euler(0f, 0f, aligner.rotationZ);

            for (int i = 0; i < count; i++)
            {
                GameObject instance;
                if (PrefabUtility.IsPartOfPrefabAsset(aligner.prefab))
                {
                    instance = (GameObject)PrefabUtility.InstantiatePrefab(aligner.prefab, aligner.transform);
                }
                else
                {
                    instance = Instantiate(aligner.prefab, aligner.transform);
                }

                if (instance == null) continue;
                Undo.RegisterCreatedObjectUndo(instance, "Spawn Aligned Prefab");
                instance.name = $"{aligner.namePrefix}{i}";
                instance.transform.localPosition = aligner.ComputeLocalPosition(i);
                instance.transform.localRotation = localRot;
            }

            Undo.CollapseUndoOperations(group);
            EditorUtility.SetDirty(aligner.gameObject);
        }

        public static void AlignExisting(PrefabRowAligner aligner)
        {
            if (aligner == null) return;

            var children = new List<Transform>();
            for (int i = 0; i < aligner.transform.childCount; i++)
                children.Add(aligner.transform.GetChild(i));

            Undo.RecordObjects(children.ToArray(), "Align Existing Prefabs");
            Quaternion localRot = Quaternion.Euler(0f, 0f, aligner.rotationZ);

            for (int i = 0; i < children.Count; i++)
            {
                children[i].localPosition = aligner.ComputeLocalPosition(i);
                children[i].localRotation = localRot;
            }
        }

        public static void ClearChildren(PrefabRowAligner aligner)
        {
            if (aligner == null) return;
            for (int i = aligner.transform.childCount - 1; i >= 0; i--)
            {
                Undo.DestroyObjectImmediate(aligner.transform.GetChild(i).gameObject);
            }
        }
    }
}
