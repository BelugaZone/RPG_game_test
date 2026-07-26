using UnityEditor;
using UnityEngine;
using System.Text;

public class LogPlayerHierarchyScript
{
    [MenuItem("RPG/Log Player Hierarchy")]
    public static void Execute()
    {
        string prefabPath = "Assets/RPG/Prefabs/Player.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab != null)
        {
            Transform rHand = null;
            Transform[] allT = prefab.GetComponentsInChildren<Transform>(true);
            foreach (var t in allT) {
                if (t.name == "R_hand_container") rHand = t;
            }
            
            if (rHand != null) {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("R_hand_container children:");
                for(int i=0; i<rHand.childCount; i++) {
                    sb.AppendLine(" - " + rHand.GetChild(i).name);
                }
                Debug.Log(sb.ToString());
            } else {
                Debug.Log("R_hand_container NOT FOUND in Player.prefab");
            }

            Transform lHand = null;
            foreach (var t in allT) {
                if (t.name == "L_shield_container") lHand = t;
            }

            if (lHand != null) {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("L_shield_container children:");
                for(int i=0; i<lHand.childCount; i++) {
                    sb.AppendLine(" - " + lHand.GetChild(i).name);
                }
                Debug.Log(sb.ToString());
            } else {
                Debug.Log("L_shield_container NOT FOUND in Player.prefab");
            }
            
            // Also let's find if BRB_weapon_Bow exists ANYWHERE in the prefab
            Transform bow = null;
            foreach (var t in allT) {
                if (t.name == "BRB_weapon_Bow") bow = t;
            }
            if (bow != null) {
                Debug.Log("BRB_weapon_Bow found at path: " + GetPath(bow));
            } else {
                Debug.Log("BRB_weapon_Bow NOT FOUND ANYWHERE in Player.prefab");
            }
        }
    }
    
    static string GetPath(Transform current) {
        if (current.parent == null)
            return "/" + current.name;
        return GetPath(current.parent) + "/" + current.name;
    }
}
