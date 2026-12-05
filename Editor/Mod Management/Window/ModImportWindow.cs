using UnityEditor;
using UnityEngine;

public class ModImportWindow : EditorWindow
{
    
    public static void Open()
    {
        var window = GetWindow<ModImportWindow>("Import External Mod");
        window.minSize = new Vector2(430, 250);
    }

    public void OnEnable()
    {
        
    }
    public void OnGUI()
    {
        
    }

}
