using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Crea el material del chorro del extintor (URP Particles/Unlit con textura
// suave generada) y lo cablea a ExtintorJugador.materialChorro en la escena.
// Sin material asignado, el ParticleSystemRenderer creado por código usa el
// material por defecto de URP, que se ve morado/magenta en vez de blanco.
public static class ArreglarChorro
{
    const string EscenaRuta = "Assets/Scenes/ficct_v1.unity";
    const string RutaMat = "Assets/Materiales/Mat_ChorroExtintor.mat";
    const string RutaTex = "Assets/Materiales/CirculoSuave.asset";

    static Texture2D TexturaSuave()
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaTex);
        if (tex != null) return tex;

        tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 64; x++)
            {
                float dx = (x - 31.5f) / 32f;
                float dy = (y - 31.5f) / 32f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        AssetDatabase.CreateAsset(tex, RutaTex);
        return tex;
    }

    static Material MaterialChorro()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(RutaMat);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
            {
                Debug.LogError("No se encontro el shader Universal Render Pipeline/Particles/Unlit");
                return null;
            }
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, RutaMat);
        }

        // Particles/Unlit usa _BaseMap como textura principal.
        mat.SetTexture("_BaseMap", TexturaSuave());
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        // Superficie transparente con blending alfa normal.
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", 5f);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", 10f);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        mat.renderQueue = 3000;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    public static void Run()
    {
        var escena = EditorSceneManager.OpenScene(EscenaRuta, OpenSceneMode.Single);
        var jugador = Object.FindFirstObjectByType<ExtintorJugador>();
        var mat = MaterialChorro();
        if (jugador == null || mat == null) { Debug.LogError("Falta ExtintorJugador o material del chorro"); EditorApplication.Exit(1); }

        var so = new SerializedObject(jugador);
        so.FindProperty("materialChorro").objectReferenceValue = mat;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(escena);
        bool ok = EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets();
        Debug.Log($"ARREGLAR_CHORRO {(ok ? "PASS" : "FAIL")} material={mat.name} shader={mat.shader.name} textura={(mat.GetTexture("_BaseMap") != null)}");
        EditorApplication.Exit(ok ? 0 : 1);
    }

    public static void Verificar()
    {
        EditorSceneManager.OpenScene(EscenaRuta, OpenSceneMode.Single);
        var jugador = Object.FindFirstObjectByType<ExtintorJugador>();
        bool ok = jugador != null;
        string d = "";
        if (jugador != null)
        {
            var so = new SerializedObject(jugador);
            var mat = so.FindProperty("materialChorro").objectReferenceValue as Material;
            bool conTextura = mat != null && (mat.GetTexture("_BaseMap") != null || mat.mainTexture != null);
            ok = mat != null && mat.shader != null && mat.shader.name.Contains("Particles/Unlit") && conTextura;
            d = $"material={(mat != null ? mat.name : "null")} shader={(mat != null && mat.shader != null ? mat.shader.name : "-")} textura={conTextura}";
        }
        Debug.Log("VERIFICAR_CHORRO " + (ok ? "PASS" : "FAIL") + " " + d);
        EditorApplication.Exit(ok ? 0 : 1);
    }
}
