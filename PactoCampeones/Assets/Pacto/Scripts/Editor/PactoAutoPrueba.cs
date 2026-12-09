using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Pacto.EditorTools
{
    /// <summary>
    /// Prueba en el editor sin tocar nada: pone la vista Game en vertical 1080×1920 y pulsa Play.
    /// Desde la línea de comandos: Unity.exe -projectPath . -executeMethod Pacto.EditorTools.PactoAutoPrueba.Run -autotest -autotestOut carpeta
    /// Con -autotest el juego se juega solo, guarda capturas y, al terminar, cierra el editor.
    /// </summary>
    [InitializeOnLoad]
    public static class PactoAutoPrueba
    {
        static PactoAutoPrueba()
        {
            if (!Environment.GetCommandLineArgs().Contains("-autotest")) return;
            EditorApplication.playModeStateChanged += s =>
            {
                if (s == PlayModeStateChange.EnteredEditMode) EditorApplication.Exit(0);
            };
        }

        [MenuItem("Pacto de Campeones/Probar en vertical (1080x1920)")]
        public static void Run()
        {
            SetPortrait();
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        /// <summary>Añade (si falta) y elige la resolución 1080×1920 en la vista Game.</summary>
        public static void SetPortrait()
        {
            const int w = 1080, h = 1920;
            var asm = typeof(Editor).Assembly;
            var sizesType = asm.GetType("UnityEditor.GameViewSizes");
            var single = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var sizes = single.GetProperty("instance").GetValue(null);
            var group = sizesType.GetProperty("currentGroup").GetValue(sizes);
            var groupType = group.GetType();
            int total = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null);
            int index = -1;
            for (int i = 0; i < total; i++)
            {
                var s = groupType.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
                if ((int)s.GetType().GetProperty("width").GetValue(s) == w && (int)s.GetType().GetProperty("height").GetValue(s) == h) { index = i; break; }
            }
            if (index < 0)
            {
                var sizeType = asm.GetType("UnityEditor.GameViewSize");
                var kind = asm.GetType("UnityEditor.GameViewSizeType");
                var size = Activator.CreateInstance(sizeType, Enum.Parse(kind, "FixedResolution"), w, h, "Vertical 1080x1920");
                groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
                index = total;
            }
            var gv = EditorWindow.GetWindow(asm.GetType("UnityEditor.GameView"));
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var sel = gv.GetType().GetMethod("SizeSelectionCallback", flags);
            if (sel != null) sel.Invoke(gv, new object[] { index, null });
            else gv.GetType().GetProperty("selectedSizeIndex", flags)?.SetValue(gv, index);
            Debug.Log("[Pacto] Vista Game en 1080x1920");
        }
    }
}
