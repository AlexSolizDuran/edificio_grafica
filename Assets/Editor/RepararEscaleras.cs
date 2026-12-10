using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Las escaleras del edificio están formadas por dos tramos perpendiculares
// que no llegan a tocarse: falta el descanso intermedio y el borde superior
// hacia el pasillo. Este paso añade esas plataformas (visibles y con colisión)
// para que el jugador y el NavMesh puedan subir y bajar.
// Además, como los peldaños (22 cm) son más estrechos que el radio del agente,
// se añaden rampas invisibles sin colisión que el NavMesh sí puede hornear.
public static class RepararEscaleras
{
    const string EscenaRuta = "Assets/ficct_v1.unity";

    static GameObject Plataforma(Transform padre, string nombre, Vector3 centro, Vector3 tamano, Material mat, bool collider = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.position = centro;
        go.transform.localScale = tamano;
        go.layer = 6; // Escenario (se hornea en el NavMesh)
        go.isStatic = true;
        if (!collider)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }
        if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static Material MaterialInvisible()
    {
        string ruta = "Assets/Materiales/Mat_NavRampa.mat";
        var existente = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (existente != null) return existente;

        var sh = Shader.Find("Universal Render Pipeline/Unlit");
        var m = new Material(sh);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetColor("_BaseColor", new Color(0f, 0f, 0f, 0f));
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = 3000;
        AssetDatabase.CreateAsset(m, ruta);
        AssetDatabase.SaveAssets();
        return m;
    }

    static void Rampa(Transform padre, string nombre, Vector3 desde, Vector3 hasta, float ancho, Material mat)
    {
        var centro = (desde + hasta) * 0.5f;
        var delta = hasta - desde;
        float largo = new Vector2(delta.x, delta.y).magnitude;
        float angulo = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
        var go = Plataforma(padre, nombre, centro, new Vector3(largo, 0.04f, ancho), mat, collider: false);
        go.transform.rotation = Quaternion.Euler(0f, 0f, angulo);
    }

    // Une dos islas del NavMesh (pasillo y escalera) mediante un enlace
    // bidireccional. Los agentes lo recorren como si fuera un tramo más.
    static void Enlace(Transform padre, string nombre, Vector3 desde, Vector3 hasta)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.position = Vector3.zero;
        var enlace = go.AddComponent<Unity.AI.Navigation.NavMeshLink>();
        enlace.startPoint = desde;
        enlace.endPoint = hasta;
        enlace.width = 1.8f;
        enlace.bidirectional = true;
        enlace.agentTypeID = 0;
        enlace.area = 0;
        enlace.autoUpdate = false;
    }

    public static void Run()
    {
        var escena = EditorSceneManager.OpenScene(EscenaRuta, OpenSceneMode.Single);
        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_Pared.mat");
        if (mat == null) mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_Patio.mat");
        var invisible = MaterialInvisible();

        float[] pisos = { -3f, 0f, 3f, 6f };
        int creados = 0;
        for (int i = 0; i < pisos.Length; i++)
        {
            float y = pisos[i];
            var raiz = GameObject.Find(i == 0 ? "PLANTA_BAJA" : "PISO" + i);
            if (raiz == null) continue;

            var root = raiz.transform.Find("Descansos_Escalera");
            if (root != null) Object.DestroyImmediate(root.gameObject);
            var goRoot = new GameObject("Descansos_Escalera");
            goRoot.transform.SetParent(raiz.transform, false);

            // Descanso inferior: une el pasillo (x>=25) con la base de la
            // rampa, que queda dentro del hueco de la escalera.
            Plataforma(goRoot.transform, "Descanso_Inferior",
                new Vector3(25.30f, y + 0.06f, -23.00f),
                new Vector3(2.00f, 0.15f, 2.60f), mat);
            creados++;

            // Descanso entre el tramo bajo y el tramo alto. Se hace más grueso
            // y amplio para solapar con holgura los extremos de ambas rampas.
            Plataforma(goRoot.transform, "Descanso_Medio",
                new Vector3(22.25f, y + 1.50f, -21.75f),
                new Vector3(1.60f, 0.30f, 3.30f), mat);
            creados++;

            // Borde superior: une el último escalón con el pasillo del piso siguiente.
            Plataforma(goRoot.transform, "Descanso_Superior",
                new Vector3(24.85f, y + 3f - 0.075f, -20.50f),
                new Vector3(1.20f, 0.15f, 2.40f), mat);
            creados++;

            // Rampas de navegación (invisibles, sin colisión). Ambas terminan
            // exactamente en la cota superior del descanso medio (y+1.65) y en
            // el mismo punto para que el horneado las una.
            Rampa(goRoot.transform, "Rampa_Nav_Tramo1",
                new Vector3(24.80f, y + 0.12f, -23.00f),
                new Vector3(22.25f, y + 1.65f, -23.00f), 2.70f, invisible);
            Rampa(goRoot.transform, "Rampa_Nav_Tramo2",
                new Vector3(22.25f, y + 1.65f, -20.50f),
                new Vector3(24.55f, y + 3.00f, -20.50f), 2.70f, invisible);
            creados += 2;
        }

        // Enlaces de navegación: el descanso intermedio queda bajo el forjado
        // superior y el NavMesh lo descarta por falta de altura libre. Un enlace
        // por vuelo conecta la base y la cima de la escalera de cada piso.
        var raizEnlaces = GameObject.Find("EnlacesEscalera")?.transform;
        if (raizEnlaces != null) Object.DestroyImmediate(raizEnlaces.gameObject);
        var goEnlaces = new GameObject("EnlacesEscalera");
        var escenaActual = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(
            goEnlaces, escenaActual);
        int enlaces = 0;
        for (int i = 0; i < pisos.Length; i++)
        {
            float y = pisos[i];
            Enlace(goEnlaces.transform, $"Enlace_P{i}_Vuelo",
                new Vector3(24.80f, y + 0.20f, -23.00f),
                new Vector3(24.55f, y + 3.00f, -20.50f));
            enlaces++;
        }

        EditorSceneManager.MarkSceneDirty(escena);
        bool guardada = EditorSceneManager.SaveScene(escena);
        bool ok = guardada && creados == 20 && enlaces == 4;
        Debug.Log($"REPARAR_ESCALERAS {(ok ? "PASS" : "FAIL")} guardada={guardada} piezas={creados} enlaces={enlaces}");
        EditorApplication.Exit(ok ? 0 : 1);
    }
}

