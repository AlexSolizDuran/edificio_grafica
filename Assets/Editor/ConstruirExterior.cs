using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Paso 2a: exterior del simulacro.
//  - Patio sur + veredas este/oeste/norte, cerco perimetral con colisiones.
//  - Abre la salida principal al final del pasillo de PB (x25..29, z22).
//  - Deja todas las puertas abiertas al inicio y en la capa Interactuable (8)
//    para que el NavMesh no las tome como obstaculo.
//  - Marca la puerta de la oficina incendiada del P2 como puerta de mision.
//  - Mueve el PuntoEncuentro al patio.
public static class ConstruirExterior
{
    const float Y = -3.05f;
    const int CapaEscenario = 6;
    const int CapaInteractuable = 8;

    static Material matPared, matMetal, matPatio;

    static GameObject Cubo(Transform padre, string nombre, Vector3 posMundo, Vector3 tamano, Material mat, bool collider = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.position = posMundo;
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = tamano;
        go.layer = CapaEscenario;
        go.isStatic = true;
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        var col = go.GetComponent<Collider>();
        if (col != null) col.enabled = collider;
        return go;
    }

    static Material CrearMaterialPatio()
    {
        string ruta = "Assets/Materiales/Mat_Patio.mat";
        var existente = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (existente != null) return existente;

        var sh = Shader.Find("Universal Render Pipeline/Lit");
        var m = new Material(sh);
        m.SetColor("_BaseColor", new Color(0.40f, 0.42f, 0.40f));
        m.SetFloat("_Smoothness", 0.15f);
        m.SetFloat("_Metallic", 0f);
        AssetDatabase.CreateAsset(m, ruta);
        AssetDatabase.SaveAssets();
        return m;
    }

    static GameObject BuscarRaiz(Scene escena, string nombre)
    {
        foreach (var r in escena.GetRootGameObjects())
            if (r.name == nombre) return r;
        return null;
    }

    public static void Run()
    {
        matPared = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_Pared.mat");
        matMetal = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_Metal.mat");
        matPatio = CrearMaterialPatio();

        var escena = EditorSceneManager.OpenScene("Assets/ficct_v1.unity", OpenSceneMode.Single);
        var pb = BuscarRaiz(escena, "PLANTA_BAJA");
        if (pb == null) { Debug.LogError("Falta PLANTA_BAJA"); EditorApplication.Exit(1); }

        // ---------- EXTERIOR ----------
        var ext = GameObject.Find("EXTERIOR");
        if (ext == null)
        {
            ext = new GameObject("EXTERIOR");
            ext.transform.position = Vector3.zero;
        }
        var t = ext.transform;

        // Patio sur y veredas que rodean el edificio, rasantes con la PB.
        Cubo(t, "Patio_Sur", new Vector3(28f, Y - 0.10f, 29f), new Vector3(32f, 0.20f, 14f), matPatio);
        Cubo(t, "Vereda_Este", new Vector3(39f, Y - 0.10f, -12f), new Vector3(10f, 0.20f, 68f), matPatio);
        Cubo(t, "Vereda_Oeste", new Vector3(16f, Y - 0.10f, -12f), new Vector3(8f, 0.20f, 68f), matPatio);
        Cubo(t, "Vereda_Norte", new Vector3(28f, Y - 0.10f, -40.25f), new Vector3(32f, 0.20f, 11.5f), matPatio);

        // Cerco perimetral (muro bajo + riel metalico).
        void Cerco(string nombre, Vector3 centro, Vector3 tamano)
        {
            Cubo(t, nombre, centro, tamano, matPared);
            Cubo(t, nombre + "_Riel", centro + Vector3.up * (tamano.y * 0.5f + 0.06f),
                new Vector3(tamano.x, 0.12f, tamano.z), matMetal, collider: false);
        }
        float ym = Y + 0.7f;
        Cerco("Cerco_Sur", new Vector3(28f, ym, 36f), new Vector3(32f, 1.4f, 0.2f));
        Cerco("Cerco_Norte", new Vector3(28f, ym, -46f), new Vector3(32f, 1.4f, 0.2f));
        Cerco("Cerco_Oeste", new Vector3(12f, ym, -5f), new Vector3(0.2f, 1.4f, 82f));
        Cerco("Cerco_Este", new Vector3(44f, ym, -5f), new Vector3(0.2f, 1.4f, 82f));

        // ---------- SALIDA PRINCIPAL SUR ----------
        var paredSur = pb.transform.Find("Pared_Norte_PB");
        if (paredSur != null) Object.DestroyImmediate(paredSur.gameObject);
        var entrada = new GameObject("Entrada_Principal");
        entrada.layer = CapaEscenario;
        entrada.transform.SetParent(pb.transform, false);
        entrada.transform.position = Vector3.zero;

        // Dintel sobre la abertura de 4 m; el vano queda libre de -3 a -0.9.
        var dintel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        dintel.name = "Dintel_Entrada";
        dintel.transform.SetParent(entrada.transform, false);
        dintel.transform.position = new Vector3(27f, -0.45f, 22f);
        dintel.transform.localScale = new Vector3(4f, 0.9f, 0.2f);
        dintel.layer = CapaEscenario;
        dintel.isStatic = true;
        dintel.GetComponent<Renderer>().sharedMaterial = matPared;

        // ---------- PUERTAS ----------
        var puertas = new List<PuertaAbrible>(Object.FindObjectsByType<PuertaAbrible>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        int abiertas = 0, capa = 0;
        Transform puertaMision = null;
        foreach (var p in puertas)
        {
            var so = new SerializedObject(p);
            so.FindProperty("abiertaAlInicio").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            abiertas++;

            foreach (var tr in p.GetComponentsInChildren<Transform>(true))
            {
                if (tr.gameObject.layer != CapaInteractuable) capa++;
                tr.gameObject.layer = CapaInteractuable;
            }
        }

        // Oficina del P2 en x34, z-24.5: su puerta es la mision del humo.
        var piso2 = BuscarRaiz(escena, "PISO2");
        foreach (Transform h in piso2.transform)
        {
            string asset = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(h.gameObject);
            if (!asset.EndsWith("/Oficina.prefab")) continue;
            if (Mathf.Abs(h.position.x - 34f) > 0.5f || Mathf.Abs(h.position.z + 24.5f) > 0.5f) continue;
            puertaMision = h.GetComponentInChildren<PuertaAbrible>(true).transform;
        }
        if (puertaMision != null)
        {
            var soM = new SerializedObject(puertaMision.GetComponent<PuertaAbrible>());
            soM.FindProperty("esPuertaPrincipal").boolValue = true;
            soM.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- PUNTO DE ENCUENTRO ----------
        var punto = GameObject.Find("PuntoEncuentro");
        if (punto == null) { Debug.LogError("Falta PuntoEncuentro"); EditorApplication.Exit(1); }
        punto.transform.position = new Vector3(28f, Y, 29f);

        EditorSceneManager.MarkSceneDirty(escena);
        bool guardada = EditorSceneManager.SaveScene(escena);
        bool ok = guardada && puertaMision != null && puertas.Count >= 30;
        Debug.Log($"CONSTRUIR_EXTERIOR {(ok ? "PASS" : "FAIL")} guardada={guardada} puertas={puertas.Count} abiertas={abiertas} capaCambiada={capa} mision={(puertaMision != null ? puertaMision.parent.name : "NULL")}");
        EditorApplication.Exit(ok ? 0 : 1);
    }

    public static void Verificar()
    {
        var escena = EditorSceneManager.OpenScene("Assets/ficct_v1.unity", OpenSceneMode.Single);
        var pb = BuscarRaiz(escena, "PLANTA_BAJA");
        bool ok = true;
        string d = "";

        var ext = GameObject.Find("EXTERIOR");
        d += $"exterior={(ext != null)} ";
        if (ext == null) { Debug.Log("VERIFICAR_EXTERIOR FAIL sin EXTERIOR"); EditorApplication.Exit(1); }

        bool Cerca(float a, float e, float tol = 0.05f) => Mathf.Abs(a - e) < tol;
        foreach (var (n, x0, x1, z0, z1) in new[]
        {
            ("Patio_Sur", 12f, 44f, 22f, 36f),
            ("Vereda_Este", 34f, 44f, -46f, 22f),
            ("Vereda_Oeste", 12f, 20f, -46f, 22f),
            ("Vereda_Norte", 12f, 44f, -46f, -34.5f),
        })
        {
            var go = ext.transform.Find(n);
            if (go == null) { ok = false; d += $"falta:{n} "; continue; }
            Bounds b = go.GetComponent<Renderer>().bounds;
            bool bien = Cerca(b.min.x, x0) && Cerca(b.max.x, x1) && Cerca(b.min.z, z0) && Cerca(b.max.z, z1) && Cerca(b.max.y, Y);
            d += $"{n}[y{b.max.y:F2} {(bien ? "OK" : "MAL")}] ";
            if (!bien) ok = false;
        }

        int cercos = 0;
        foreach (var n in new[] { "Cerco_Sur", "Cerco_Norte", "Cerco_Oeste", "Cerco_Este" })
        {
            var go = ext.transform.Find(n);
            if (go != null && go.GetComponent<Collider>() != null) cercos++;
        }
        d += $"cercos={cercos} ";
        if (cercos != 4) ok = false;

        // Entrada principal
        bool sinPared = pb.transform.Find("Pared_Norte_PB") == null;
        var entrada = pb.transform.Find("Entrada_Principal");
        var dintel = entrada != null ? entrada.Find("Dintel_Entrada") : null;
        d += $"sinParedSur={sinPared} dintel={(dintel != null)} ";
        if (!sinPared || dintel == null) ok = false;

        // Puertas abiertas, en capa 8 y con mision
        var puertas = Object.FindObjectsByType<PuertaAbrible>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int malAbiertas = 0, malCapa = 0, mision = 0;
        foreach (var p in puertas)
        {
            var so = new SerializedObject(p);
            if (!so.FindProperty("abiertaAlInicio").boolValue) malAbiertas++;
            foreach (var tr in p.GetComponentsInChildren<Transform>(true))
                if (tr.gameObject.layer != CapaInteractuable) { malCapa++; break; }
            if (so.FindProperty("esPuertaPrincipal").boolValue) mision++;
        }
        d += $"puertas={puertas.Length} malAbiertas={malAbiertas} malCapa={malCapa} mision={mision} ";
        if (puertas.Length < 30 || malAbiertas != 0 || malCapa != 0 || mision != 1) ok = false;

        var punto = GameObject.Find("PuntoEncuentro");
        bool puntoOk = punto != null && Vector3.Distance(punto.transform.position, new Vector3(28f, Y, 29f)) < 0.01f;
        d += $"punto={punto?.transform.position} ok={puntoOk} ";
        if (!puntoOk) ok = false;

        Debug.Log("VERIFICAR_EXTERIOR " + (ok ? "PASS" : "FAIL") + " " + d);
        EditorApplication.Exit(ok ? 0 : 1);
    }
}
