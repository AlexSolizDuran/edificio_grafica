using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.ProBuilder;

// Genera (y regenera) los prefabs del proyecto FICCT. El aula se arma
// desde cero con cubos propios (sin tiles de 6 m). Ejecutar desde el menu:
//   Herramientas > FICCT > Crear prefabs del proyecto
// o en batch: -executeMethod CrearPrefabsProyecto.CrearTodo
//
// Origenes (importante):
//  - Aula: esquina noroeste a ras de piso. Este = +X, Sur = +Z. Mide 5 x 9 m.
//    La puerta va metida 0,8 m dentro del aula respecto a la pared este,
//    en un nicho con jambas laterales que cierran el hueco.
//  - Puerta_Aula: pivot = bisagra a ras de piso y pegada al lado de la pared
//    (jamba norte). La hoja se extiende hacia +Z y abre hacia adentro (-X).
//  - Escalera: base a ras de piso, sube hacia +Z hasta +3 m (un piso).
//    12 peldaños de losa IDENTICOS de 1,8 x 0,10 x 0,22 m (huella corta),
//    apoyados en dos zancas inclinadas. Recorrido total 2,64 m.
//  - Oficina: 5 x 5 m como el Aula (origen noroeste, este = +X). Puerta
//    NORMAL en el plano de la pared este, en su extremo sur (sin nicho).
//    Una ventana centrada en la pared oeste.
//  - Bano: 5 x 6 x 3 m, misma orientacion. Puerta normal en el extremo sur
//    de la pared este. 4 letrinas contra la pared oeste (mirando al este),
//    2 lavamanos contra la este con su espejo encima de cada uno.
//  - Letrina / Lavamanos / Espejo: origen a ras de piso, centro del mueble.
//    Frente hacia +Z (el tanque/grifo van atras, en -Z).
public static class CrearPrefabsProyecto
{
    const string DirPrefabs = "Assets/Prefabs";
    const string DirMateriales = "Assets/Materiales";
    const string DirShaders = "Assets/Shaders";

    static int capaEscenario;
    static int capaInteractuable;

    static Material matMadera, matPizarra, matMetal, matPantalla, matDerrumbe, matLuzEmergencia, matPersonaHerida, matPersonaDesorientada, matVidrio;
    static Material matPorcelana, matEspejo, matAzulejo;
    static Material matParedExistente, matSalidaExistente, matPisoExistente, matSenalSalida;

    [MenuItem("Herramientas/FICCT/Crear prefabs del proyecto")]
    public static void CrearTodo()
    {
        capaEscenario = LayerMask.NameToLayer("Escenario");
        capaInteractuable = LayerMask.NameToLayer("Interactuable");

        CrearMateriales();

        CrearPizarra();
        CrearPuertaAula();
        CrearSilla();
        CrearEscritorio();
        CrearPuertaExtintorYVarios();
        CrearMesaLaboratorio();
        CrearMesaGrande();
        CrearMesaConSilla();
        CrearComputadora();
        CrearLetrina();
        CrearLavamanos();
        CrearEspejo();
        CrearEscalera();
        CrearExtintor();
        CrearRutaBloqueada();
        CrearSenalSalida();
        CrearLuzEmergencia();
        CrearPuntoEncuentro();
        CrearPersonaRescatable();
        CrearPersonaDesorientada();
        CrearAula();
        CrearAulaPizarraNorte();
        CrearLaboratorio();
        CrearOficina();
        CrearBano();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("PREFABS_CREADOS Proyecto FICCT completo.");
    }

    // Regenera SOLO la escalera (para no tocar el resto de prefabs ya
    // colocados en las escenas). Batch:
    // -executeMethod CrearPrefabsProyecto.CrearSoloEscalera
    public static void CrearSoloEscalera()
    {
        capaEscenario = LayerMask.NameToLayer("Escenario");
        capaInteractuable = LayerMask.NameToLayer("Interactuable");
        CrearMateriales();
        CrearEscalera();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("PREFABS_CREADOS Escalera regenerada.");
    }

    // Regenera SOLO la mesa grande de biblioteca. Batch:
    // -executeMethod CrearPrefabsProyecto.CrearSoloMesaGrande
    public static void CrearSoloMesaGrande()
    {
        capaEscenario = LayerMask.NameToLayer("Escenario");
        capaInteractuable = LayerMask.NameToLayer("Interactuable");
        CrearMateriales();
        CrearMesaGrande();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("PREFABS_CREADOS Mesa_Grande regenerada.");
    }

    // Regenera SOLO el conjunto mesa+silla. Batch:
    // -executeMethod CrearPrefabsProyecto.CrearSoloMesaConSilla
    public static void CrearSoloMesaConSilla()
    {
        capaEscenario = LayerMask.NameToLayer("Escenario");
        capaInteractuable = LayerMask.NameToLayer("Interactuable");
        CrearMateriales();
        CrearMesaConSilla();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("PREFABS_CREADOS MesaConSilla regenerada.");
    }

    // ---------- Materiales ----------

    static void CrearMateriales()
    {
        matMadera = MaterialNuevo("Mat_Madera", new Color(0.42f, 0.27f, 0.14f));
        matPizarra = MaterialNuevo("Mat_Pizarra", new Color(0.07f, 0.17f, 0.13f));
        matMetal = MaterialNuevo("Mat_Metal", new Color(0.55f, 0.57f, 0.60f));
        matPantalla = MaterialNuevo("Mat_Pantalla", new Color(0.02f, 0.03f, 0.06f));
        matDerrumbe = MaterialNuevo("Mat_Derrumbe", new Color(0.38f, 0.35f, 0.31f));
        matLuzEmergencia = MaterialNuevo("Mat_LuzEmergencia", new Color(0.8f, 0.05f, 0.05f), new Color(1f, 0.05f, 0.05f) * 2f);
        matPersonaHerida = MaterialNuevo("Mat_PersonaHerida", new Color(1f, 0.42f, 0.10f));
        matPersonaDesorientada = MaterialNuevo("Mat_PersonaDesorientada", new Color(0.92f, 0.78f, 0.18f));
        matPorcelana = MaterialNuevo("Mat_Porcelana", new Color(0.92f, 0.95f, 0.97f));
        if (matPorcelana.HasProperty("_Smoothness")) matPorcelana.SetFloat("_Smoothness", 0.85f);
        matEspejo = MaterialNuevo("Mat_Espejo", new Color(0.75f, 0.86f, 0.92f));
        if (matEspejo.HasProperty("_Metallic")) matEspejo.SetFloat("_Metallic", 1f);
        if (matEspejo.HasProperty("_Smoothness")) matEspejo.SetFloat("_Smoothness", 1f);
        matAzulejo = MaterialNuevo("Mat_Azulejo", new Color(0.68f, 0.85f, 0.88f));
        if (matAzulejo.HasProperty("_Smoothness")) matAzulejo.SetFloat("_Smoothness", 0.75f);

        CrearMaterialSenal();
        CrearMaterialVidrio();

        matParedExistente = AssetDatabase.LoadAssetAtPath<Material>(DirMateriales + "/Mat_Pared.mat");
        matSalidaExistente = AssetDatabase.LoadAssetAtPath<Material>(DirMateriales + "/Mat_Salida.mat");
        matPisoExistente = AssetDatabase.LoadAssetAtPath<Material>(DirMateriales + "/Mat_Piso.mat");
    }

    // Material de las señales de salida desde el Shader Graph SenalSalida.
    // Propiedad _Estado: 0 normal, 1 emergencia, 2 bloqueada.
    static void CrearMaterialSenal()
    {
        string rutaShader = DirShaders + "/SenalSalida.shadergraph";
        string rutaMat = DirMateriales + "/Mat_SenalSalida.mat";
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(rutaShader);
        if (shader == null)
        {
            Debug.LogError("No se encontro el shader de senal en " + rutaShader);
            return;
        }
        var existente = AssetDatabase.LoadAssetAtPath<Material>(rutaMat);
        if (existente != null)
        {
            matSenalSalida = existente;
            return;
        }
        var mat = new Material(shader);
        mat.name = "Mat_SenalSalida";
        if (mat.HasProperty("_Estado"))
            mat.SetFloat("_Estado", 0f);
        AssetDatabase.CreateAsset(mat, rutaMat);
        matSenalSalida = mat;
    }

    // Material transparente celeste para los vidrios de las ventanas.
    static void CrearMaterialVidrio()
    {
        string ruta = DirMateriales + "/Mat_Vidrio.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        bool nuevo = mat == null;
        if (nuevo)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.name = "Mat_Vidrio";
        }

        var color = new Color(0.65f, 0.85f, 0.95f, 0.35f);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        // Transparencia en URP Lit (Unity 6): _Surface=1 + blending alfa.
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_SrcBlendAlpha")) mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_DstBlendAlpha")) mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.9f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = 3000;

        if (nuevo)
            AssetDatabase.CreateAsset(mat, ruta);
        matVidrio = mat;
    }

    static Material MaterialNuevo(string nombre, Color color, Color? emision = null)
    {
        string ruta = DirMateriales + "/" + nombre + ".mat";
        var existente = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (existente != null) return existente;

        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.name = nombre;
        mat.SetColor("_BaseColor", color);
        mat.SetColor("_Color", color);
        mat.SetFloat("_Smoothness", 0.5f);
        if (emision.HasValue)
        {
            mat.SetColor("_EmissionColor", emision.Value);
            mat.EnableKeyword("_EMISSION");
        }
        AssetDatabase.CreateAsset(mat, ruta);
        return mat;
    }

    // ---------- Helpers ----------

    static GameObject Nodo(Transform padre, string nombre, Vector3 pos, Vector3 euler, int capa)
    {
        var go = new GameObject(nombre);
        go.layer = capa;
        if (padre != null) go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = euler;
        return go;
    }

    static GameObject Cubo(Transform padre, string nombre, Vector3 pos, Vector3 tamano, Material mat, Vector3 euler = default, bool conCollider = true, int capa = -1)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = tamano;
        var rend = go.GetComponent<Renderer>();
        if (mat != null) rend.sharedMaterial = mat;
        if (capa >= 0) go.layer = capa;
        var col = go.GetComponent<Collider>();
        if (col != null) col.enabled = conCollider;
        return go;
    }

    static GameObject Cilindro(Transform padre, string nombre, Vector3 pos, float radio, float alto, Material mat, Vector3 euler = default, bool conCollider = true, int capa = -1)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = euler;
        // El cilindro primitivo mide 1 de diametro x 2 de alto.
        go.transform.localScale = new Vector3(radio * 2f, alto * 0.5f, radio * 2f);
        var rend = go.GetComponent<Renderer>();
        if (mat != null) rend.sharedMaterial = mat;
        if (capa >= 0) go.layer = capa;
        var col = go.GetComponent<Collider>();
        if (col != null) col.enabled = conCollider;
        return go;
    }

    static GameObject Instanciar(string rutaPrefab, Transform padre, string nombre, Vector3 pos, float rotY, int capa = -1)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
        if (asset == null) { Debug.LogError("Falta prefab: " + rutaPrefab); return null; }
        var inst = PrefabUtility.InstantiatePrefab(asset, padre) as GameObject;
        inst.name = nombre;
        inst.transform.localPosition = pos;
        inst.transform.localEulerAngles = new Vector3(0f, rotY, 0f);
        if (capa >= 0)
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = capa;
        return inst;
    }

    // Guarda el prefab CONSERVANDO los IDs internos (fileID) del asset
    // existente: la raiz se edita en el lugar (LoadPrefabContents) y solo
    // se reemplazan sus hijos. Borrar y recrear el asset asignaba IDs
    // nuevos y las escenas perdian las posiciones de las instancias ya
    // colocadas (quedaban apiladas en el origen). Los hijos nuevos reciben
    // IDs nuevos, pero eso no afecta a las instancias colocadas.
    static void Guardar(GameObject raiz, string nombre)
    {
        string ruta = DirPrefabs + "/" + nombre + ".prefab";
        bool ok;
        var existente = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (existente == null)
        {
            PrefabUtility.SaveAsPrefabAsset(raiz, ruta, out ok);
            Object.DestroyImmediate(raiz);
        }
        else
        {
            var destino = PrefabUtility.LoadPrefabContents(ruta);
            destino.name = raiz.name;
            destino.layer = raiz.layer;
            destino.transform.localPosition = raiz.transform.localPosition;
            destino.transform.localRotation = raiz.transform.localRotation;
            destino.transform.localScale = raiz.transform.localScale;
            SincronizarComponentes(raiz, destino);
            for (int i = destino.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(destino.transform.GetChild(i).gameObject);
            foreach (Transform hijo in raiz.transform)
                CopiarNodo(hijo.gameObject, destino.transform);
            PrefabUtility.SaveAsPrefabAsset(destino, ruta, out ok);
            PrefabUtility.UnloadPrefabContents(destino);
            Object.DestroyImmediate(raiz);
        }
        if (!ok) Debug.LogError("No se pudo guardar " + ruta);
        else Debug.Log("Prefab creado: " + ruta);
    }

    // Copia un nodo del arbol recien armado hacia el contenido del prefab.
    // Si el nodo es la raiz de una instancia anidada (ej. Puerta_Aula dentro
    // del Aula), instancia su prefab para no perder el enlace; si es un
    // objeto comun, lo crea y copia sus componentes e hijos.
    static void CopiarNodo(GameObject origen, Transform padreDestino)
    {
        bool esInstancia = EsRaizDeInstancia(origen, out GameObject fuentePrefab);
        GameObject destino;
        if (esInstancia)
        {
            destino = PrefabUtility.InstantiatePrefab(fuentePrefab, padreDestino) as GameObject;
        }
        else
        {
            destino = new GameObject(origen.name);
            destino.transform.SetParent(padreDestino, false);
        }
        destino.name = origen.name;
        destino.layer = origen.layer;
        destino.transform.localPosition = origen.transform.localPosition;
        destino.transform.localRotation = origen.transform.localRotation;
        destino.transform.localScale = origen.transform.localScale;
        SincronizarComponentes(origen, destino);
        if (!esInstancia)
        {
            foreach (Transform hijo in origen.transform)
                CopiarNodo(hijo.gameObject, destino.transform);
        }
    }

    // True si el objeto es la raiz de una instancia de prefab (su padre no
    // pertenece a la misma instancia).
    static bool EsRaizDeInstancia(GameObject go, out GameObject fuente)
    {
        fuente = PrefabUtility.GetCorrespondingObjectFromSource(go);
        if (fuente == null) return false;
        var padre = go.transform.parent;
        if (padre == null) return true;
        var fuentePadre = PrefabUtility.GetCorrespondingObjectFromSource(padre.gameObject);
        return fuentePadre == null || fuente.transform.parent == null ||
               fuente.transform.parent.gameObject != fuentePadre;
    }

    // Deja destino con los mismos componentes (y valores) que origen:
    // agrega los que faltan, copia sus propiedades serializadas y quita
    // los que sobren (nunca el Transform).
    static void SincronizarComponentes(GameObject origen, GameObject destino)
    {
        var usados = new HashSet<Component>();
        usados.Add(destino.transform);
        foreach (var co in origen.GetComponents<Component>())
        {
            if (co is Transform) continue;
            Component cd = null;
            foreach (var c in destino.GetComponents<Component>())
            {
                if (!usados.Contains(c) && c.GetType() == co.GetType()) { cd = c; break; }
            }
            if (cd == null) cd = destino.AddComponent(co.GetType());
            usados.Add(cd);
            CopiarPropiedadesSerializadas(co, cd);
            // El "enabled" de algunos componentes no se copia por el
            // iterador serializado (quedaba siempre activado): se asigna
            // directo segun el tipo.
            if (co is Behaviour behO && cd is Behaviour behD) behD.enabled = behO.enabled;
            if (co is Collider colO && cd is Collider colD)
            {
                colD.enabled = colO.enabled;
                colD.isTrigger = colO.isTrigger;
            }
            if (co is Renderer rendO && cd is Renderer rendD) rendD.enabled = rendO.enabled;
            // Las listas de materiales y las mallas no siempre se copian por
            // el iterador serializado; se asignan directo.
            if (co is Renderer ro && cd is Renderer rd) rd.sharedMaterials = ro.sharedMaterials;
            if (co is MeshFilter fo && cd is MeshFilter fd) fd.sharedMesh = fo.sharedMesh;
            if (co is MeshCollider mo && cd is MeshCollider md) md.sharedMesh = mo.sharedMesh;
        }
        foreach (var c in destino.GetComponents<Component>())
        {
            if (!usados.Contains(c)) Object.DestroyImmediate(c);
        }
    }

    static void CopiarPropiedadesSerializadas(Component origen, Component destino)
    {
        var soO = new SerializedObject(origen);
        var soD = new SerializedObject(destino);
        var it = soO.GetIterator();
        if (!it.NextVisible(true)) return;
        do
        {
            if (it.propertyPath == "m_ObjectHideFlags" || it.propertyPath == "m_CorrespondingSourceObject" ||
                it.propertyPath == "m_PrefabInstance" || it.propertyPath == "m_PrefabAsset") continue;
            var pd = soD.FindProperty(it.propertyPath);
            if (pd == null) continue;
            switch (it.propertyType)
            {
                case SerializedPropertyType.Integer: pd.intValue = it.intValue; break;
                case SerializedPropertyType.Boolean: pd.boolValue = it.boolValue; break;
                case SerializedPropertyType.Float: pd.floatValue = it.floatValue; break;
                case SerializedPropertyType.String: pd.stringValue = it.stringValue; break;
                case SerializedPropertyType.Color: pd.colorValue = it.colorValue; break;
                case SerializedPropertyType.ObjectReference: pd.objectReferenceValue = it.objectReferenceValue; break;
                case SerializedPropertyType.Enum: pd.enumValueIndex = it.enumValueIndex; break;
                case SerializedPropertyType.Vector2: pd.vector2Value = it.vector2Value; break;
                case SerializedPropertyType.Vector3: pd.vector3Value = it.vector3Value; break;
                case SerializedPropertyType.Vector4: pd.vector4Value = it.vector4Value; break;
                case SerializedPropertyType.Quaternion: pd.quaternionValue = it.quaternionValue; break;
                case SerializedPropertyType.Rect: pd.rectValue = it.rectValue; break;
                case SerializedPropertyType.Bounds: pd.boundsValue = it.boundsValue; break;
                case SerializedPropertyType.Character: pd.intValue = it.intValue; break;
            }
        } while (it.NextVisible(false));
        soD.ApplyModifiedProperties();
    }

    static void CapaRecursiva(GameObject raiz, int capa)
    {
        foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
            t.gameObject.layer = capa;
    }

    // ---------- Prefabs definidos ----------

    // Pizarra de 3,0 x 1,2 m centrada en la pared sur. Origen: pie, centro.
    // El frente mira hacia +Z; al colocarla en el aula se rota 180°.
    static void CrearPizarra()
    {
        var raiz = Nodo(null, "Pizarra", Vector3.zero, Vector3.zero, capaEscenario);
        Cubo(raiz.transform, "Marco", new Vector3(0f, 1.5f, -0.01f), new Vector3(3.2f, 1.4f, 0.04f), matMadera);
        Cubo(raiz.transform, "Tablero", new Vector3(0f, 1.5f, 0.025f), new Vector3(3.0f, 1.2f, 0.05f), matPizarra, conCollider: false);
        Cubo(raiz.transform, "Bandeja", new Vector3(0f, 0.87f, 0.06f), new Vector3(3.0f, 0.04f, 0.12f), matMetal, conCollider: false);
        Guardar(raiz, "Pizarra");
    }

    // Hoja de madera 1,0 x 2,1 m. Pivot = bisagra pegada al lado de la pared.
    static void CrearPuertaAula()
    {
        var raiz = Nodo(null, "Puerta_Aula", Vector3.zero, Vector3.zero, capaInteractuable);
        raiz.AddComponent<PuertaAbrible>();

        // Hoja: se extiende hacia +Z desde la bisagra.
        Cubo(raiz.transform, "Hoja", new Vector3(0f, 1.05f, 0.5f), new Vector3(0.05f, 2.1f, 1.0f), matMadera, capa: capaInteractuable);
        // Bisagra metalica en el borde de la pared.
        Cilindro(raiz.transform, "Bisagra", new Vector3(0f, 1.05f, 0f), 0.03f, 2.1f, matMetal, conCollider: false, capa: capaInteractuable);
        // Manija del lado interior (-X).
        Cubo(raiz.transform, "Manija", new Vector3(-0.07f, 1.05f, 0.9f), new Vector3(0.1f, 0.04f, 0.04f), matMetal, conCollider: false, capa: capaInteractuable);

        Guardar(raiz, "Puerta_Aula");
    }

    static void CrearSilla()
    {
        var raiz = Nodo(null, "Silla", Vector3.zero, Vector3.zero, capaEscenario);
        Cubo(raiz.transform, "Asiento", new Vector3(0f, 0.45f, 0f), new Vector3(0.45f, 0.05f, 0.45f), matMadera);
        Cubo(raiz.transform, "Respaldo", new Vector3(0f, 0.78f, -0.21f), new Vector3(0.45f, 0.5f, 0.05f), matMadera);
        foreach (var sx in new[] { -0.19f, 0.19f })
            foreach (var sz in new[] { -0.19f, 0.19f })
                Cilindro(raiz.transform, "Pata", new Vector3(sx, 0.22f, sz), 0.02f, 0.45f, matMetal, conCollider: false);
        Guardar(raiz, "Silla");
    }

    static void CrearEscritorio()
    {
        var raiz = Nodo(null, "Escritorio", Vector3.zero, Vector3.zero, capaEscenario);
        Cubo(raiz.transform, "Tablero", new Vector3(0f, 0.74f, 0f), new Vector3(0.7f, 0.04f, 0.5f), matMadera);
        Cubo(raiz.transform, "LateralIzq", new Vector3(-0.32f, 0.36f, 0f), new Vector3(0.04f, 0.72f, 0.46f), matMadera);
        Cubo(raiz.transform, "LateralDer", new Vector3(0.32f, 0.36f, 0f), new Vector3(0.04f, 0.72f, 0.46f), matMadera);
        Guardar(raiz, "Escritorio");
    }

    // Sin contenido propio: marcador de orden; los prefabs reales siguen abajo.
    static void CrearPuertaExtintorYVarios() { }

    static void CrearMesaLaboratorio()
    {
        var raiz = Nodo(null, "Mesa_Laboratorio", Vector3.zero, Vector3.zero, capaEscenario);
        Cubo(raiz.transform, "Tablero", new Vector3(0f, 0.9f, 0f), new Vector3(1.8f, 0.06f, 0.8f), matMetal);
        foreach (var sx in new[] { -0.8f, 0.8f })
            foreach (var sz in new[] { -0.32f, 0.32f })
                Cubo(raiz.transform, "Pata", new Vector3(sx, 0.44f, sz), new Vector3(0.07f, 0.88f, 0.07f), matMetal, conCollider: false);
        Guardar(raiz, "Mesa_Laboratorio");
    }

    // Mesa grande de lectura (biblioteca): tablero de 2,4 x 1,2 m a 0,77 m
    // de alto, paneles laterales, travesaño inferior y divisor central
    // elevado a lo largo del eje X. Origen a ras de piso, centro del tablero.
    static void CrearMesaGrande()
    {
        var raiz = Nodo(null, "Mesa_Grande", Vector3.zero, Vector3.zero, capaEscenario);
        Cubo(raiz.transform, "Tablero", new Vector3(0f, 0.74f, 0f), new Vector3(2.4f, 0.06f, 1.2f), matMadera);
        Cubo(raiz.transform, "DivisorCentral", new Vector3(0f, 0.92f, 0f), new Vector3(2.2f, 0.30f, 0.04f), matMadera);
        foreach (var sx in new[] { -1.05f, 1.05f })
            Cubo(raiz.transform, sx < 0f ? "LateralOeste" : "LateralEste", new Vector3(sx, 0.36f, 0f), new Vector3(0.08f, 0.72f, 1.0f), matMadera);
        Cubo(raiz.transform, "Travesano", new Vector3(0f, 0.25f, 0f), new Vector3(2.0f, 0.08f, 0.08f), matMadera, conCollider: false);
        Guardar(raiz, "Mesa_Grande");
    }

    // Conjunto mesa + silla para aulas: escritorio centrado en el origen y
    // silla 0,55 m atras (+Z), mirando hacia el escritorio (rotada 180).
    // El alumno se sienta mirando hacia -Z local.
    static void CrearMesaConSilla()
    {
        var raiz = Nodo(null, "MesaConSilla", Vector3.zero, Vector3.zero, capaEscenario);
        Instanciar(DirPrefabs + "/Escritorio.prefab", raiz.transform, "Escritorio", Vector3.zero, 0f);
        Instanciar(DirPrefabs + "/Silla.prefab", raiz.transform, "Silla", new Vector3(0f, 0f, 0.55f), 180f);
        Guardar(raiz, "MesaConSilla");
    }

    // Origen: superficie del escritorio/mesa (y=0 sobre el tablero).
    static void CrearComputadora()
    {
        var raiz = Nodo(null, "Computadora", Vector3.zero, Vector3.zero, capaEscenario);
        Cubo(raiz.transform, "Teclado", new Vector3(0f, 0.015f, 0.16f), new Vector3(0.45f, 0.03f, 0.16f), matPantalla, conCollider: false);
        Cubo(raiz.transform, "BaseMonitor", new Vector3(0f, 0.02f, -0.1f), new Vector3(0.24f, 0.04f, 0.18f), matPantalla, conCollider: false);
        Cubo(raiz.transform, "Soporte", new Vector3(0f, 0.16f, -0.14f), new Vector3(0.07f, 0.28f, 0.05f), matPantalla, conCollider: false);
        Cubo(raiz.transform, "Monitor", new Vector3(0f, 0.42f, -0.15f), new Vector3(0.56f, 0.36f, 0.04f), matPantalla, new Vector3(-8f, 0f, 0f), conCollider: false);
        Guardar(raiz, "Computadora");
    }

    // Escalera de un piso (3 m): 12 PELDAÑOS DE LOSA IDENTICOS y mas cortos
    // que antes (huella 0,22 m en vez de 0,28 m; recorrido total 2,64 m).
    // Cada peldaño mide exactamente lo mismo: 1,8 de ancho x 0,10 de grosor
    // x 0,22 de huella. Suben 0,25 m por paso (contrahuella) apoyados en dos
    // zancas inclinadas bajo sus extremos. Contrahuella abierta (sin riser).
    static void CrearEscalera()
    {
        var raiz = Nodo(null, "Escalera", Vector3.zero, Vector3.zero, capaEscenario);
        const int pasos = 12;
        const float contrahuella = 0.25f;
        const float huella = 0.22f;
        const float ancho = 1.8f;
        const float grosor = 0.10f;
        float run = pasos * huella; // 2,64 m de recorrido

        // Peldaños: todas las losas del mismo tamaño, solo cambia su altura
        // y su posicion a lo largo del recorrido.
        for (int i = 0; i < pasos; i++)
        {
            Cubo(raiz.transform, "Paso_" + (i + 1),
                new Vector3(0f, contrahuella * (i + 1) - grosor * 0.5f, huella * (i + 0.5f)),
                new Vector3(ancho, grosor, huella), matParedExistente);
        }

        // Zancas inclinadas bajo los extremos de los peldaños. Su cara
        // superior sigue la linea que une los centros inferiores de las
        // losas; el centro se desplaza media altura de zanca hacia abajo
        // (perpendicular a la pendiente) y un poco hacia arriba en la
        // pendiente para que el extremo bajo no se entierre en el piso.
        float angulo = Mathf.Atan2(3f, run) * Mathf.Rad2Deg;
        float angRad = angulo * Mathf.Deg2Rad;
        float zPrimero = huella * 0.5f;
        float yPrimero = contrahuella - grosor;
        float zUltimo = huella * (pasos - 0.5f);
        float yUltimo = 3f - grosor;
        float medioZ = (zPrimero + zUltimo) * 0.5f;
        float medioY = (yPrimero + yUltimo) * 0.5f;
        float distCentros = Mathf.Sqrt(Mathf.Pow(zUltimo - zPrimero, 2) + Mathf.Pow(yUltimo - yPrimero, 2));
        const float altoZanca = 0.32f;
        float cz = medioZ + Mathf.Sin(angRad) * altoZanca * 0.5f + Mathf.Cos(angRad) * 0.15f;
        float cy = medioY - Mathf.Cos(angRad) * altoZanca * 0.5f + Mathf.Sin(angRad) * 0.15f;
        foreach (var sx in new[] { -0.8f, 0.8f })
        {
            Cubo(raiz.transform, sx < 0f ? "Zanca_Oeste" : "Zanca_Este",
                new Vector3(sx, cy, cz), new Vector3(0.08f, altoZanca, distCentros + 0.2f),
                matParedExistente, new Vector3(-angulo, 0f, 0f));
        }

        // Pasamanos inclinados a ambos lados.
        float largo = Mathf.Sqrt(9f + Mathf.Pow(run, 2)) + 0.4f;
        foreach (var sx in new[] { -0.85f, 0.85f })
        {
            Cilindro(raiz.transform, "Pasamanos", new Vector3(sx, 2.4f, run / 2f), 0.03f, largo, matMetal, new Vector3(90f - angulo, 0f, 0f), conCollider: false);
            Cilindro(raiz.transform, "PosteBajo", new Vector3(sx, 0.45f, 0.12f), 0.025f, 0.9f, matMetal, conCollider: false);
            Cilindro(raiz.transform, "PosteAlto", new Vector3(sx, 3.45f, run - 0.12f), 0.025f, 0.9f, matMetal, conCollider: false);
        }
        Guardar(raiz, "Escalera");
    }

    // Aula 5 x 9 x 3 m armada desde cero con cubos (sin prefabs de 6 m).
    // En ambas variantes la puerta SIGUE EN LA ESQUINA de la pared este
    // (frente a las ventanas del oeste), metida 0,8 m en un nicho. Lo unico
    // que cambia es la pizarra:
    //  - "Aula": puerta en la esquina noreste; pizarra centrada al sur.
    //  - "Aula_PizarraNorte": puerta en la esquina sureste (la opuesta) y la
    //    pizarra cruza al frente, centrada en la pared norte. Nunca queda
    //    frente a las ventanas (pared este).
    static void CrearAula() => ConstruirAula("Aula", false);
    static void CrearAulaPizarraNorte() => ConstruirAula("Aula_PizarraNorte", true);

    static void ConstruirAula(string nombre, bool pizarraAlNorte)
    {
        var raiz = Nodo(null, nombre, Vector3.zero, Vector3.zero, capaEscenario);

        const float ancho = 5f;        // X (oeste -> este)
        const float largo = 9f;        // Z (norte -> sur)
        const float alto = 3f;
        const float espesor = 0.2f;
        const float puertaAlto = 2.1f;
        const float profundidadReceso = 0.8f;
        // Hueco de la puerta este EN LA ESQUINA, pegado a la cara interior
        // de la pared de su extremo: z 0,1..1,1 en "Aula" (noreste) y
        // z 7,9..8,9 en "Aula_PizarraNorte" (sureste).
        float puertaZ0 = pizarraAlNorte ? largo - 1.1f : 0.1f;
        float puertaZ1 = puertaZ0 + 1.0f;

        Material matPiso = matPisoExistente;
        Material matPared = matParedExistente;

        // Piso: una sola losa de 5 x 9 m.
        Cubo(raiz.transform, "Piso", new Vector3(ancho * 0.5f, -0.1f, largo * 0.5f),
            new Vector3(ancho, 0.2f, largo), matPiso);

        // Paredes norte y sur enteras (la puerta siempre va en la este).
        Cubo(raiz.transform, "Pared_Norte", new Vector3(ancho * 0.5f, alto * 0.5f, 0f),
            new Vector3(ancho, alto, espesor), matPared);
        Cubo(raiz.transform, "Pared_Sur", new Vector3(ancho * 0.5f, alto * 0.5f, largo),
            new Vector3(ancho, alto, espesor), matPared);

        // Pared oeste (la que esta frente a la puerta) con 4 ventanas de
        // 1,2 x 1,2 m entre y=0,9 y y=2,1, centradas en 4 modulos iguales
        // de 2,25 m: centros z = 1,125 / 3,375 / 5,625 / 7,875.
        // Se arma con antepecho bajo, dintel alto y pilares entre ventanas.
        const float ventanaAncho = 1.2f;
        const float ventanaY0 = 0.9f;
        const float ventanaY1 = 2.1f;
        const int cantidadVentanas = 4;
        float ventanaYCentro = (ventanaY0 + ventanaY1) * 0.5f;
        float ventanaAlto = ventanaY1 - ventanaY0;

        Cubo(raiz.transform, "Antepecho_Oeste", new Vector3(0f, ventanaY0 * 0.5f, largo * 0.5f),
            new Vector3(espesor, ventanaY0, largo), matPared);
        Cubo(raiz.transform, "Dintel_Oeste", new Vector3(0f, (ventanaY1 + alto) * 0.5f, largo * 0.5f),
            new Vector3(espesor, alto - ventanaY1, largo), matPared);

        float extremoAnterior = 0f;
        for (int i = 0; i < cantidadVentanas; i++)
        {
            float centro = largo * (i + 0.5f) / cantidadVentanas;
            float inicio = centro - ventanaAncho * 0.5f;
            float fin = centro + ventanaAncho * 0.5f;

            if (inicio > extremoAnterior)
                Cubo(raiz.transform, "Pilar_Oeste_" + (i + 1),
                    new Vector3(0f, ventanaYCentro, (extremoAnterior + inicio) * 0.5f),
                    new Vector3(espesor, ventanaAlto, inicio - extremoAnterior), matPared);

            string n = "Ventana_" + (i + 1);
            Cubo(raiz.transform, n + "_Vidrio", new Vector3(0f, ventanaYCentro, centro),
                new Vector3(0.04f, ventanaAlto, ventanaAncho), matVidrio, conCollider: false);
            Cubo(raiz.transform, n + "_MarcoArriba", new Vector3(0f, ventanaY1 - 0.04f, centro),
                new Vector3(espesor + 0.04f, 0.08f, ventanaAncho), matMetal);
            Cubo(raiz.transform, n + "_MarcoAbajo", new Vector3(0f, ventanaY0 + 0.04f, centro),
                new Vector3(espesor + 0.08f, 0.08f, ventanaAncho + 0.08f), matMetal);
            Cubo(raiz.transform, n + "_MarcoNorte", new Vector3(0f, ventanaYCentro, inicio + 0.04f),
                new Vector3(espesor + 0.04f, ventanaAlto, 0.08f), matMetal);
            Cubo(raiz.transform, n + "_MarcoSur", new Vector3(0f, ventanaYCentro, fin - 0.04f),
                new Vector3(espesor + 0.04f, ventanaAlto, 0.08f), matMetal);
            Cubo(raiz.transform, n + "_MarcoCentro", new Vector3(0f, ventanaYCentro, centro),
                new Vector3(espesor + 0.04f, ventanaAlto, 0.06f), matMetal);

            extremoAnterior = fin;
        }
        if (largo > extremoAnterior)
            Cubo(raiz.transform, "Pilar_Oeste_Final",
                new Vector3(0f, ventanaYCentro, (extremoAnterior + largo) * 0.5f),
                new Vector3(espesor, ventanaAlto, largo - extremoAnterior), matPared);

        if (!pizarraAlNorte)
        {
            // ---- Variante principal: puerta en la esquina noreste ----
            // Cierre de la esquina NE (la pared norte llega hasta x=5,0).
            Cubo(raiz.transform, "Esquina_Noreste", new Vector3(ancho, alto * 0.5f, 0f),
                new Vector3(espesor, alto, espesor), matPared);

            // Pared este desde el hueco de la esquina (z=1,1) hasta el sur,
            // mas el dintel sobre el hueco (z 0,1..1,1).
            Cubo(raiz.transform, "Pared_Este_Sur", new Vector3(ancho, alto * 0.5f, (puertaZ1 + largo) * 0.5f),
                new Vector3(espesor, alto, largo - puertaZ1), matPared);
            Cubo(raiz.transform, "Dintel_Este", new Vector3(ancho, (puertaAlto + alto) * 0.5f, (puertaZ0 + puertaZ1) * 0.5f),
                new Vector3(espesor, alto - puertaAlto, puertaZ1 - puertaZ0), matPared);

            // Nicho de 0,8 m: solo hace falta la jamba sur, porque la pared
            // norte ya cierra el lado norte del nicho en la esquina.
            float puertaX = ancho - profundidadReceso; // plano de la hoja: 4,2
            float hastaParedEste = ancho + espesor * 0.5f; // cara exterior este: 5,1
            float largoReceso = hastaParedEste - puertaX;  // 0,9 (0,8 útil + metido en la pared)
            float centroRecesoX = (puertaX + hastaParedEste) * 0.5f;
            Cubo(raiz.transform, "Receso_Sur", new Vector3(centroRecesoX, alto * 0.5f, puertaZ1 + espesor * 0.5f),
                new Vector3(largoReceso, alto, espesor), matPared);
            float hastaCaraInteriorEste = ancho - espesor * 0.5f; // 4,9
            Cubo(raiz.transform, "Dintel_Receso", new Vector3((puertaX + hastaCaraInteriorEste) * 0.5f, (puertaAlto + alto) * 0.5f, (puertaZ0 + puertaZ1) * 0.5f),
                new Vector3(hastaCaraInteriorEste - puertaX, alto - puertaAlto, puertaZ1 - puertaZ0), matPared);

            // Hoja en la esquina, metida 0,8 m. Bisagra en la pared norte
            // (z=0,1); abre justo hasta quedar paralela a esa pared.
            var puertaInst = Instanciar(DirPrefabs + "/Puerta_Aula.prefab", raiz.transform, "Puerta_Aula", new Vector3(puertaX, 0f, puertaZ0), 0f);
            var puertaScript = puertaInst.GetComponent<PuertaAbrible>();
            if (puertaScript != null)
            {
                var soPuerta = new SerializedObject(puertaScript);
                soPuerta.FindProperty("anguloAbierta").floatValue = -90f;
                soPuerta.ApplyModifiedProperties();
            }

            // Pizarra centrada en la pared sur, mirando hacia el interior.
            Instanciar(DirPrefabs + "/Pizarra.prefab", raiz.transform, "Pizarra", new Vector3(ancho * 0.5f, 0f, largo - 0.12f), 180f);
        }
        else
        {
            // ---- Variante PizarraNorte: puerta en la esquina sureste y
            // la pizarra cruza al frente (pared norte). La puerta sigue en
            // una esquina de la pared este, frente a las ventanas; la
            // pizarra NO va frente a las ventanas (nada en la pared este).
            // Cierre de la esquina SE (la pared sur llega hasta x=5,0).
            Cubo(raiz.transform, "Esquina_Sureste", new Vector3(ancho, alto * 0.5f, largo),
                new Vector3(espesor, alto, espesor), matPared);

            // Pared este desde el norte hasta el hueco de la esquina
            // (z=7,9), mas el dintel sobre el hueco (z 7,9..8,9).
            Cubo(raiz.transform, "Pared_Este_Norte", new Vector3(ancho, alto * 0.5f, puertaZ0 * 0.5f),
                new Vector3(espesor, alto, puertaZ0), matPared);
            Cubo(raiz.transform, "Dintel_Este", new Vector3(ancho, (puertaAlto + alto) * 0.5f, (puertaZ0 + puertaZ1) * 0.5f),
                new Vector3(espesor, alto - puertaAlto, puertaZ1 - puertaZ0), matPared);

            // Nicho de 0,8 m: solo hace falta la jamba norte, porque la
            // pared sur ya cierra el lado sur del nicho en la esquina.
            float puertaX = ancho - profundidadReceso; // plano de la hoja: 4,2
            float hastaParedEste = ancho + espesor * 0.5f; // cara exterior este: 5,1
            float largoReceso = hastaParedEste - puertaX;  // 0,9 (0,8 util + metido en la pared)
            float centroRecesoX = (puertaX + hastaParedEste) * 0.5f;
            Cubo(raiz.transform, "Receso_Norte", new Vector3(centroRecesoX, alto * 0.5f, puertaZ0 - espesor * 0.5f),
                new Vector3(largoReceso, alto, espesor), matPared);
            float hastaCaraInteriorEste = ancho - espesor * 0.5f; // 4,9
            Cubo(raiz.transform, "Dintel_Receso", new Vector3((puertaX + hastaCaraInteriorEste) * 0.5f, (puertaAlto + alto) * 0.5f, (puertaZ0 + puertaZ1) * 0.5f),
                new Vector3(hastaCaraInteriorEste - puertaX, alto - puertaAlto, puertaZ1 - puertaZ0), matPared);

            // Hoja en la esquina sureste, metida 0,8 m. Bisagra en la
            // jamba norte del hueco (z=7,9); abre hacia adentro (oeste).
            var puertaInst = Instanciar(DirPrefabs + "/Puerta_Aula.prefab", raiz.transform, "Puerta_Aula", new Vector3(puertaX, 0f, puertaZ0), 0f);
            var puertaScript = puertaInst.GetComponent<PuertaAbrible>();
            if (puertaScript != null)
            {
                var soPuerta = new SerializedObject(puertaScript);
                soPuerta.FindProperty("anguloAbierta").floatValue = -90f;
                soPuerta.ApplyModifiedProperties();
            }

            // Pizarra cruzada al frente: centrada en la pared norte,
            // mirando hacia el interior (sur).
            Instanciar(DirPrefabs + "/Pizarra.prefab", raiz.transform, "Pizarra", new Vector3(ancho * 0.5f, 0f, 0.12f), 0f);
        }

        Guardar(raiz, nombre);
    }

    static void CrearLaboratorio()
    {
        var raiz = Nodo(null, "Laboratorio", Vector3.zero, Vector3.zero, capaEscenario);
        Instanciar(DirPrefabs + "/Aula.prefab", raiz.transform, "Aula", Vector3.zero, 0f);

        // Aula de 5 x 9 m: mesas en los cuartos del largo (z=2,25 y 6,75),
        // centradas al oeste; quedan lejos del nicho de la puerta (x>=4,2).
        foreach (var z in new[] { 2.25f, 6.75f })
        {
            Instanciar(DirPrefabs + "/Mesa_Laboratorio.prefab", raiz.transform, "Mesa_Laboratorio", new Vector3(1.8f, 0f, z), 90f);
            Instanciar(DirPrefabs + "/Computadora.prefab", raiz.transform, "Computadora", new Vector3(1.8f, 0.94f, z - 0.3f), 90f);
            Instanciar(DirPrefabs + "/Computadora.prefab", raiz.transform, "Computadora", new Vector3(1.8f, 0.94f, z + 0.3f), 90f);
            Instanciar(DirPrefabs + "/Silla.prefab", raiz.transform, "Silla", new Vector3(2.65f, 0f, z - 0.3f), -90f);
            Instanciar(DirPrefabs + "/Silla.prefab", raiz.transform, "Silla", new Vector3(2.65f, 0f, z + 0.3f), -90f);
        }

        Guardar(raiz, "Laboratorio");
    }

    // Letrina (inodoro): tanque atras (-Z), taza al frente (+Z mirando al
    // usuario). Mide ~0,50 de ancho x 0,72 de fondo x 1,04 de alto.
    // Para pegarla a una pared: rotar para que el tanque (-Z) mire a la pared.
    static void CrearLetrina()
    {
        var raiz = Nodo(null, "Letrina", Vector3.zero, Vector3.zero, capaEscenario);
        Cubo(raiz.transform, "Base", new Vector3(0f, 0.04f, 0.02f), new Vector3(0.34f, 0.08f, 0.52f), matPorcelana);
        Cilindro(raiz.transform, "Pedestal", new Vector3(0f, 0.24f, 0.02f), 0.15f, 0.40f, matPorcelana);
        var taza = Cilindro(raiz.transform, "Taza", new Vector3(0f, 0.47f, 0.06f), 0.21f, 0.16f, matPorcelana);
        taza.transform.localScale = new Vector3(0.42f, 0.08f, 0.58f); // taza ovalada
        Cubo(raiz.transform, "Tapa", new Vector3(0f, 0.57f, 0.06f), new Vector3(0.44f, 0.04f, 0.56f), matPorcelana);
        Cubo(raiz.transform, "Tanque", new Vector3(0f, 0.72f, -0.26f), new Vector3(0.46f, 0.44f, 0.18f), matPorcelana);
        Cubo(raiz.transform, "TapaTanque", new Vector3(0f, 0.97f, -0.26f), new Vector3(0.50f, 0.06f, 0.22f), matPorcelana);
        Cubo(raiz.transform, "Boton", new Vector3(0f, 1.02f, -0.26f), new Vector3(0.16f, 0.04f, 0.10f), matMetal, conCollider: false);
        Guardar(raiz, "Letrina");
    }

    // Lavamanos con pedestal: grifo atras (-Z), cuenca al frente (+Z).
    // Mide ~0,54 de ancho x 0,46 de fondo x 1,09 de alto.
    static void CrearLavamanos()
    {
        var raiz = Nodo(null, "Lavamanos", Vector3.zero, Vector3.zero, capaEscenario);
        Cilindro(raiz.transform, "Base", new Vector3(0f, 0.03f, -0.02f), 0.16f, 0.06f, matPorcelana);
        Cilindro(raiz.transform, "Pedestal", new Vector3(0f, 0.375f, -0.02f), 0.09f, 0.75f, matPorcelana);
        var cuenca = Cilindro(raiz.transform, "Cuenca", new Vector3(0f, 0.82f, 0f), 0.27f, 0.16f, matPorcelana);
        cuenca.transform.localScale = new Vector3(0.54f, 0.08f, 0.46f);
        var interior = Cilindro(raiz.transform, "Interior", new Vector3(0f, 0.895f, 0.01f), 0.20f, 0.03f, matAzulejo, conCollider: false);
        interior.transform.localScale = new Vector3(0.40f, 0.015f, 0.32f);
        Cilindro(raiz.transform, "GrifoVertical", new Vector3(0f, 0.98f, -0.19f), 0.022f, 0.20f, matMetal, conCollider: false);
        Cubo(raiz.transform, "GrifoHorizontal", new Vector3(0f, 1.07f, -0.10f), new Vector3(0.045f, 0.045f, 0.20f), matMetal, conCollider: false);
        Cubo(raiz.transform, "Manija", new Vector3(0.09f, 0.95f, -0.19f), new Vector3(0.12f, 0.03f, 0.04f), matMetal, conCollider: false);
        Guardar(raiz, "Lavamanos");
    }

    // Espejo de pared 0,54 x 0,84 m. Origen a ras de piso (el marco queda
    // entre y=1,13 y y=1,97, justo sobre un lavamanos). Frente hacia +Z.
    static void CrearEspejo()
    {
        var raiz = Nodo(null, "Espejo", Vector3.zero, Vector3.zero, capaEscenario);
        Cubo(raiz.transform, "Marco", new Vector3(0f, 1.55f, 0f), new Vector3(0.54f, 0.84f, 0.04f), matMetal);
        Cubo(raiz.transform, "Luna", new Vector3(0f, 1.55f, 0.025f), new Vector3(0.46f, 0.76f, 0.02f), matEspejo, conCollider: false);
        Guardar(raiz, "Espejo");
    }

    // Oficina comun 5 x 5 x 3 m: carcasa vacia como el Aula, pero con puerta
    // NORMAL (en el plano de la pared este, sin nicho de 0,8 m) en el extremo
    // sur de esa pared (hueco z 3,9..4,9). Una ventana de 1,5 x 1,2 m centrada
    // en la pared oeste (y 0,9..2,1), frente a la puerta.
    static void CrearOficina()
    {
        var raiz = Nodo(null, "Oficina", Vector3.zero, Vector3.zero, capaEscenario);

        const float ancho = 5f;
        const float largo = 5f;
        const float alto = 3f;
        const float espesor = 0.2f;
        const float puertaAlto = 2.1f;
        const float puertaZ0 = 3.9f;   // extremo sur de la pared este
        const float puertaZ1 = 4.9f;

        Material matPiso = matPisoExistente;
        Material matPared = matParedExistente;

        Cubo(raiz.transform, "Piso", new Vector3(ancho * 0.5f, -0.1f, largo * 0.5f),
            new Vector3(ancho, 0.2f, largo), matPiso);
        Cubo(raiz.transform, "Pared_Norte", new Vector3(ancho * 0.5f, alto * 0.5f, 0f),
            new Vector3(ancho, alto, espesor), matPared);
        Cubo(raiz.transform, "Pared_Sur", new Vector3(ancho * 0.5f, alto * 0.5f, largo),
            new Vector3(ancho, alto, espesor), matPared);

        // Pared oeste con una ventana centrada (z 1,75..3,25).
        const float ventanaY0 = 0.9f;
        const float ventanaY1 = 2.1f;
        const float ventanaCentroZ = 2.5f;
        const float ventanaAncho = 1.5f;
        float ventanaYCentro = (ventanaY0 + ventanaY1) * 0.5f;
        float ventanaAlto = ventanaY1 - ventanaY0;
        float inicio = ventanaCentroZ - ventanaAncho * 0.5f;
        float fin = ventanaCentroZ + ventanaAncho * 0.5f;

        Cubo(raiz.transform, "Antepecho_Oeste", new Vector3(0f, ventanaY0 * 0.5f, largo * 0.5f),
            new Vector3(espesor, ventanaY0, largo), matPared);
        Cubo(raiz.transform, "Dintel_Oeste", new Vector3(0f, (ventanaY1 + alto) * 0.5f, largo * 0.5f),
            new Vector3(espesor, alto - ventanaY1, largo), matPared);
        Cubo(raiz.transform, "Pilar_Oeste_Norte", new Vector3(0f, ventanaYCentro, inicio * 0.5f),
            new Vector3(espesor, ventanaAlto, inicio), matPared);
        Cubo(raiz.transform, "Pilar_Oeste_Sur", new Vector3(0f, ventanaYCentro, (fin + largo) * 0.5f),
            new Vector3(espesor, ventanaAlto, largo - fin), matPared);
        Cubo(raiz.transform, "Ventana_Vidrio", new Vector3(0f, ventanaYCentro, ventanaCentroZ),
            new Vector3(0.04f, ventanaAlto, ventanaAncho), matVidrio, conCollider: false);
        Cubo(raiz.transform, "Ventana_MarcoArriba", new Vector3(0f, ventanaY1 - 0.04f, ventanaCentroZ),
            new Vector3(espesor + 0.04f, 0.08f, ventanaAncho), matMetal);
        Cubo(raiz.transform, "Ventana_MarcoAbajo", new Vector3(0f, ventanaY0 + 0.04f, ventanaCentroZ),
            new Vector3(espesor + 0.08f, 0.08f, ventanaAncho + 0.08f), matMetal);
        Cubo(raiz.transform, "Ventana_MarcoNorte", new Vector3(0f, ventanaYCentro, inicio + 0.04f),
            new Vector3(espesor + 0.04f, ventanaAlto, 0.08f), matMetal);
        Cubo(raiz.transform, "Ventana_MarcoSur", new Vector3(0f, ventanaYCentro, fin - 0.04f),
            new Vector3(espesor + 0.04f, ventanaAlto, 0.08f), matMetal);
        Cubo(raiz.transform, "Ventana_MarcoCentro", new Vector3(0f, ventanaYCentro, ventanaCentroZ),
            new Vector3(espesor + 0.04f, ventanaAlto, 0.06f), matMetal);

        // Pared este con la puerta normal en el extremo sur (sin nicho):
        // tramo norte hasta el hueco (z=3,9), dintel sobre el hueco y el
        // poste de la esquina sureste.
        Cubo(raiz.transform, "Esquina_Sureste", new Vector3(ancho, alto * 0.5f, largo),
            new Vector3(espesor, alto, espesor), matPared);
        Cubo(raiz.transform, "Pared_Este_Norte", new Vector3(ancho, alto * 0.5f, puertaZ0 * 0.5f),
            new Vector3(espesor, alto, puertaZ0), matPared);
        Cubo(raiz.transform, "Dintel_Este", new Vector3(ancho, (puertaAlto + alto) * 0.5f, (puertaZ0 + puertaZ1) * 0.5f),
            new Vector3(espesor, alto - puertaAlto, puertaZ1 - puertaZ0), matPared);

        // Hoja en el plano de la pared (x=5,0), bisagra en z=3,9. Abre hacia
        // adentro (oeste) con el angulo normal del prefab (-95 grados).
        Instanciar(DirPrefabs + "/Puerta_Aula.prefab", raiz.transform, "Puerta_Aula", new Vector3(ancho, 0f, puertaZ0), 0f);

        Guardar(raiz, "Oficina");
    }

    // Cuarto de bano 5 x 6 x 3 m. Puerta normal en el extremo sur de la pared
    // este (hueco z 4,9..5,9). 4 letrinas contra la pared oeste mirando al
    // este (centros z = 1,0 / 2,4 / 3,8 / 5,2). 2 lavamanos contra la pared
    // este mirando al oeste (z = 1,5 / 3,0), cada uno con su espejo encima.
    // Paredes de azulejo; deja libre el pasillo central este-oeste.
    static void CrearBano()
    {
        var raiz = Nodo(null, "Bano", Vector3.zero, Vector3.zero, capaEscenario);

        const float ancho = 5f;
        const float largo = 6f;
        const float alto = 3f;
        const float espesor = 0.2f;
        const float puertaAlto = 2.1f;
        const float puertaZ0 = 4.9f;   // extremo sur de la pared este
        const float puertaZ1 = 5.9f;

        Material matPiso = matPisoExistente;
        Material matPared = matAzulejo;

        Cubo(raiz.transform, "Piso", new Vector3(ancho * 0.5f, -0.1f, largo * 0.5f),
            new Vector3(ancho, 0.2f, largo), matPiso);
        Cubo(raiz.transform, "Pared_Norte", new Vector3(ancho * 0.5f, alto * 0.5f, 0f),
            new Vector3(ancho, alto, espesor), matPared);
        Cubo(raiz.transform, "Pared_Sur", new Vector3(ancho * 0.5f, alto * 0.5f, largo),
            new Vector3(ancho, alto, espesor), matPared);
        Cubo(raiz.transform, "Pared_Oeste", new Vector3(0f, alto * 0.5f, largo * 0.5f),
            new Vector3(espesor, alto, largo), matPared);

        Cubo(raiz.transform, "Esquina_Sureste", new Vector3(ancho, alto * 0.5f, largo),
            new Vector3(espesor, alto, espesor), matPared);
        Cubo(raiz.transform, "Pared_Este_Norte", new Vector3(ancho, alto * 0.5f, puertaZ0 * 0.5f),
            new Vector3(espesor, alto, puertaZ0), matPared);
        Cubo(raiz.transform, "Dintel_Este", new Vector3(ancho, (puertaAlto + alto) * 0.5f, (puertaZ0 + puertaZ1) * 0.5f),
            new Vector3(espesor, alto - puertaAlto, puertaZ1 - puertaZ0), matPared);
        Instanciar(DirPrefabs + "/Puerta_Aula.prefab", raiz.transform, "Puerta_Aula", new Vector3(ancho, 0f, puertaZ0), 0f);

        // 4 letrinas: frente +Z local del prefab pasa a +X (yaw 90), tanque
        // pegado a la pared oeste (x=0,48 deja el fondo justo en la cara
        // interior x=0,10).
        float[] centrosLetrinas = { 1.0f, 2.4f, 3.8f, 5.2f };
        for (int i = 0; i < centrosLetrinas.Length; i++)
            Instanciar(DirPrefabs + "/Letrina.prefab", raiz.transform, "Letrina_" + (i + 1),
                new Vector3(0.48f, 0f, centrosLetrinas[i]), 90f);

        // 2 lavamanos contra la pared este, mirando al oeste (yaw -90: el
        // grifo queda junto a la pared), con su espejo justo encima.
        float[] centrosLavamanos = { 1.5f, 3.0f };
        for (int i = 0; i < centrosLavamanos.Length; i++)
        {
            Instanciar(DirPrefabs + "/Lavamanos.prefab", raiz.transform, "Lavamanos_" + (i + 1),
                new Vector3(4.66f, 0f, centrosLavamanos[i]), -90f);
            Instanciar(DirPrefabs + "/Espejo.prefab", raiz.transform, "Espejo_" + (i + 1),
                new Vector3(4.88f, 0f, centrosLavamanos[i]), -90f);
        }

        Guardar(raiz, "Bano");
    }

    // ---------- Prefabs extra para el proyecto ----------

    static void CrearExtintor()
    {
        var raiz = Nodo(null, "Extintor", Vector3.zero, Vector3.zero, capaInteractuable);
        raiz.AddComponent<ExtintorRecogible>();
        var cuerpo = Cilindro(raiz.transform, "Cuerpo", new Vector3(0f, 0.28f, 0f), 0.09f, 0.45f, matLuzEmergencia, capa: capaInteractuable);
        cuerpo.GetComponent<Collider>().isTrigger = true;
        Cilindro(raiz.transform, "Cuello", new Vector3(0f, 0.54f, 0f), 0.035f, 0.09f, matMetal, conCollider: false, capa: capaInteractuable);
        Cubo(raiz.transform, "Manija", new Vector3(0f, 0.6f, 0f), new Vector3(0.18f, 0.03f, 0.05f), matMetal, conCollider: false, capa: capaInteractuable);
        Cilindro(raiz.transform, "Manguera", new Vector3(0.12f, 0.38f, 0f), 0.018f, 0.34f, matPantalla, new Vector3(0f, 0f, 18f), conCollider: false, capa: capaInteractuable);
        Cubo(raiz.transform, "Boquilla", new Vector3(0.17f, 0.2f, 0f), new Vector3(0.05f, 0.14f, 0.05f), matPantalla, new Vector3(0f, 0f, 18f), conCollider: false, capa: capaInteractuable);
        Guardar(raiz, "Extintor");
    }

    static void CrearRutaBloqueada()
    {
        var raiz = Nodo(null, "RutaBloqueada", Vector3.zero, Vector3.zero, capaEscenario);
        Cubo(raiz.transform, "Escombro1", new Vector3(-0.7f, 0.4f, 0f), new Vector3(1.3f, 0.8f, 1.1f), matDerrumbe, new Vector3(0f, 20f, 6f));
        Cubo(raiz.transform, "Escombro2", new Vector3(0.6f, 0.3f, 0.25f), new Vector3(1.0f, 0.6f, 0.9f), matDerrumbe, new Vector3(0f, -35f, -8f));
        Cubo(raiz.transform, "Losa", new Vector3(0.1f, 0.95f, -0.15f), new Vector3(1.9f, 0.14f, 1.2f), matDerrumbe, new Vector3(-24f, 10f, 4f));
        Cubo(raiz.transform, "Viga", new Vector3(-0.2f, 0.18f, 0.55f), new Vector3(2.2f, 0.22f, 0.25f), matMadera, new Vector3(0f, 48f, 0f));

        var obstaculo = raiz.AddComponent<NavMeshObstacle>();
        obstaculo.shape = NavMeshObstacleShape.Box;
        obstaculo.center = new Vector3(0f, 0.8f, 0f);
        obstaculo.size = new Vector3(2.6f, 1.6f, 1.4f);
        obstaculo.carving = true;
        obstaculo.carveOnlyStationary = false;
        obstaculo.enabled = false;

        Guardar(raiz, "RutaBloqueada");
    }

    static void CrearSenalSalida()
    {
        var raiz = Nodo(null, "SenalSalida", Vector3.zero, Vector3.zero, capaEscenario);
        raiz.AddComponent<SenalSalidaEstado>();
        Cubo(raiz.transform, "Caja", new Vector3(0f, 0f, -0.012f), new Vector3(1.3f, 0.5f, 0.04f), matMetal, conCollider: false);
        Cubo(raiz.transform, "Panel", new Vector3(0f, 0f, 0.015f), new Vector3(1.2f, 0.4f, 0.05f), matSenalSalida != null ? matSenalSalida : matSalidaExistente, conCollider: false);
        Guardar(raiz, "SenalSalida");
    }

    static void CrearLuzEmergencia()
    {
        var raiz = Nodo(null, "LuzEmergencia", Vector3.zero, Vector3.zero, capaEscenario);
        Cubo(raiz.transform, "Caja", Vector3.zero, new Vector3(0.32f, 0.13f, 0.2f), matMetal, conCollider: false);
        Cubo(raiz.transform, "Lente", new Vector3(0f, 0f, 0.105f), new Vector3(0.27f, 0.09f, 0.02f), matLuzEmergencia, conCollider: false);

        var luzGo = Nodo(raiz.transform, "Luz", new Vector3(0f, 0f, 0.15f), Vector3.zero, capaEscenario);
        var luz = luzGo.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = new Color(1f, 0.12f, 0.1f);
        luz.range = 7f;
        luz.intensity = 2.5f;
        luz.enabled = false;

        Guardar(raiz, "LuzEmergencia");
    }

    static void CrearPuntoEncuentro()
    {
        var raiz = Nodo(null, "PuntoEncuentro", Vector3.zero, Vector3.zero, capaEscenario);
        Cilindro(raiz.transform, "DiscoExterior", new Vector3(0f, 0.02f, 0f), 1.1f, 0.04f, matSalidaExistente, conCollider: false);
        Cilindro(raiz.transform, "DiscoInterior", new Vector3(0f, 0.045f, 0f), 0.65f, 0.05f, matParedExistente, conCollider: false);
        Guardar(raiz, "PuntoEncuentro");
    }

    static void CrearPersonaRescatable()
    {
        CrearVariantePersona("Persona_Rescatable", matPersonaHerida, TipoPersona.Rescatable);
    }

    static void CrearPersonaDesorientada()
    {
        CrearVariantePersona("Persona_Desorientada", matPersonaDesorientada, TipoPersona.Desorientada);
    }

    static void CrearVariantePersona(string nombre, Material mat, TipoPersona tipo)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(DirPrefabs + "/Persona.prefab");
        if (asset == null) { Debug.LogError("Falta Persona.prefab"); return; }
        var inst = PrefabUtility.InstantiatePrefab(asset) as GameObject;
        inst.name = nombre;
        inst.transform.localPosition = Vector3.zero;
        foreach (var rend in inst.GetComponentsInChildren<Renderer>(true))
            rend.sharedMaterial = mat;
        var script = inst.GetComponent<PersonaEvacuando>();
        if (script != null)
        {
            var so = new SerializedObject(script);
            so.FindProperty("tipoPersona").enumValueIndex = (int)tipo;
            so.ApplyModifiedProperties();
        }
        Guardar(inst, nombre);
    }
}
