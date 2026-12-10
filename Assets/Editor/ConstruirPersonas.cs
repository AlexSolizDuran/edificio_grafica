using System.Collections.Generic;
using System.Text;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Paso 3: 32 personas con NavMesh en los 5 niveles.
//  - Rutas de patrulla propias de cada piso, velocidades y esperas variadas.
//  - 3 heridos rescatables (P1 baño, P2 oficina incendiada, P4 aula grande).
//  - 1 desorientada en el pasillo del P2.
//  - Configura el NavMeshSurface (celda 0.1) y hornea la malla.
public static class ConstruirPersonas
{
    const string EscenaRuta = "Assets/ficct_v1.unity";
    const float Y_PB = -3.05f, Y_P1 = 0f, Y_P2 = 3f, Y_P3 = 6f, Y_P4 = 9f;

    static Transform CrearRuta(Transform padre, string nombre, float y, params Vector2[] puntos)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.position = Vector3.zero;
        var lista = new List<Transform>();
        for (int i = 0; i < puntos.Length; i++)
        {
            var p = new GameObject($"{nombre}_P{i + 1}");
            p.transform.SetParent(go.transform, false);
            p.transform.position = new Vector3(puntos[i].x, y, puntos[i].y);
            lista.Add(p.transform);
        }
        return go.transform;
    }

    static GameObject CrearPersona(Transform padre, string prefab, string nombre, Vector3 pos,
                                   Transform punto, Transform ruta, float velocidad, float espera,
                                   float radioCirculo = 2f, float velocidadAngular = 45f)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
        if (asset == null) { Debug.LogError("Falta " + prefab); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, padre);
        go.name = nombre;
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        var persona = go.GetComponent<PersonaEvacuando>();
        var so = new SerializedObject(persona);
        so.FindProperty("puntoEncuentro").objectReferenceValue = punto;

        if (ruta != null)
        {
            var hijos = new List<Transform>();
            foreach (Transform h in ruta) hijos.Add(h);
            var p = so.FindProperty("puntosPatrulla");
            p.arraySize = hijos.Count;
            for (int i = 0; i < hijos.Count; i++)
                p.GetArrayElementAtIndex(i).objectReferenceValue = hijos[i];
        }
        so.FindProperty("velocidadAgente").floatValue = velocidad;
        so.FindProperty("esperaEnPunto").floatValue = espera;
        so.FindProperty("radioCirculo").floatValue = radioCirculo;
        so.FindProperty("velocidadAngularCirculo").floatValue = velocidadAngular;
        so.ApplyModifiedPropertiesWithoutUndo();

        var agente = go.GetComponent<NavMeshAgent>();
        if (agente != null)
        {
            agente.speed = velocidad;
            agente.radius = 0.28f;
            agente.height = 1.8f;
            agente.acceleration = 12f;
            agente.angularSpeed = 240f;
            agente.stoppingDistance = 0.3f;
            agente.avoidancePriority = Random.Range(20, 80);
        }
        return go;
    }

    public static void Run()
    {
        var escena = EditorSceneManager.OpenScene(EscenaRuta, OpenSceneMode.Single);
        var emergencia = GameObject.Find("Emergencia");
        var punto = GameObject.Find("PuntoEncuentro");
        if (emergencia == null || punto == null) { Debug.LogError("Falta Emergencia o PuntoEncuentro"); EditorApplication.Exit(1); }

        var raiz = emergencia.transform.Find("Personas");
        if (raiz == null)
        {
            var go = new GameObject("Personas");
            go.transform.SetParent(emergencia.transform, false);
            raiz = go.transform;
        }
        // Limpia las personas/rutas de pruebas anteriores.
        var borrar = new List<GameObject>();
        foreach (Transform h in raiz) borrar.Add(h.gameObject);
        foreach (var go in borrar) Object.DestroyImmediate(go);

        var rutas = new GameObject("Rutas");
        rutas.transform.SetParent(raiz, false);

        var rutasPB = new[]
        {
            CrearRuta(rutas.transform, "Ruta_PB_A", Y_PB, new Vector2(26f, -28f), new Vector2(26.5f, -2f), new Vector2(26f, 11f), new Vector2(27.5f, 18f)),
            CrearRuta(rutas.transform, "Ruta_PB_B", Y_PB, new Vector2(28f, -30f), new Vector2(28f, -12f), new Vector2(28f, 5f), new Vector2(27f, 15f)),
        };
        var rutasP1 = new[]
        {
            CrearRuta(rutas.transform, "Ruta_P1_A", Y_P1, new Vector2(26f, -28f), new Vector2(27f, -10f), new Vector2(26f, 8f), new Vector2(26.5f, 18f)),
            CrearRuta(rutas.transform, "Ruta_P1_B", Y_P1, new Vector2(28f, -26f), new Vector2(28f, -16f), new Vector2(28f, 2f), new Vector2(27f, 14f)),
        };
        var rutasP2 = new[]
        {
            CrearRuta(rutas.transform, "Ruta_P2_A", Y_P2, new Vector2(26f, -28f), new Vector2(27.5f, -12f), new Vector2(26f, 6f), new Vector2(27f, 16f)),
            CrearRuta(rutas.transform, "Ruta_P2_B", Y_P2, new Vector2(28f, -26f), new Vector2(26.5f, -18f), new Vector2(28f, 0f), new Vector2(26.5f, 12f)),
        };
        var rutasP3 = new[]
        {
            CrearRuta(rutas.transform, "Ruta_P3_A", Y_P3, new Vector2(26f, -28f), new Vector2(27f, -10f), new Vector2(26f, 8f), new Vector2(26.5f, 18f)),
            CrearRuta(rutas.transform, "Ruta_P3_B", Y_P3, new Vector2(28f, -26f), new Vector2(28f, -16f), new Vector2(28f, 2f), new Vector2(27f, 14f)),
        };
        var rutasP4 = new[]
        {
            CrearRuta(rutas.transform, "Ruta_P4_A", Y_P4, new Vector2(26f, -28f), new Vector2(25.5f, -20f), new Vector2(26f, 10f), new Vector2(27f, 18f)),
            CrearRuta(rutas.transform, "Ruta_P4_B", Y_P4, new Vector2(28f, -28f), new Vector2(28.5f, -14f), new Vector2(28f, 0f), new Vector2(26f, 14f)),
        };

        var personas = new List<GameObject>();
        var Pt = punto.transform;

        void Normales(float y, Transform[] rutasPiso, int cantidad, string piso)
        {
            Vector2[] inicios =
            {
                new Vector2(26f, -28f), new Vector2(28f, -14f), new Vector2(26.5f, -2f),
                new Vector2(28f, 6f), new Vector2(27f, 16f), new Vector2(26f, -22f), new Vector2(28f, 10f)
            };
            float[] velocidades = { 1.35f, 2.1f, 1.15f, 2.45f, 1.75f, 1.0f, 2.3f };
            float[] esperas = { 3f, 2f, 5.5f, 1.5f, 4f, 6f, 2.5f };
            for (int i = 0; i < cantidad; i++)
            {
                var ini = inicios[i % inicios.Length];
                var ruta = rutasPiso[i % rutasPiso.Length];
                personas.Add(CrearPersona(raiz, "Assets/Prefabs/Persona.prefab", $"Persona_{piso}_{i + 1:00}",
                    new Vector3(ini.x, y, ini.y), Pt, ruta, velocidades[i % velocidades.Length], esperas[i % esperas.Length]));
            }
        }

        Normales(Y_PB, rutasPB, 7, "PB");
        Normales(Y_P1, rutasP1, 3, "P1");
        Normales(Y_P2, rutasP2, 2, "P2");
        Normales(Y_P3, rutasP3, 3, "P3");
        Normales(Y_P4, rutasP4, 1, "P4");

        // Personas visibles dentro de las aulas comunes: patrullan el pasillo
        // central del aula antes de la alarma y evacúan al sonar. Las rutas
        // van por el eje libre de 2.4 m, lejos de mesas y puertas.
        void PersonasEnAulas(float y, string piso)
        {
            var rutaEste = CrearRuta(rutas.transform, $"Ruta_{piso}_AulaEste", y,
                new Vector2(31.5f, 1.4f), new Vector2(31.5f, 3.8f), new Vector2(31.5f, 6.2f));
            var rutaOeste = CrearRuta(rutas.transform, $"Ruta_{piso}_AulaOeste", y,
                new Vector2(22.5f, -2.4f), new Vector2(22.5f, -4.8f), new Vector2(22.5f, -7.2f));

            personas.Add(CrearPersona(raiz, "Assets/Prefabs/Persona.prefab", $"Persona_{piso}_AulaEste_1",
                new Vector3(31.5f, y, 2.3f), Pt, rutaEste, 1.30f, 2.5f));
            personas.Add(CrearPersona(raiz, "Assets/Prefabs/Persona.prefab", $"Persona_{piso}_AulaEste_2",
                new Vector3(31.5f, y, 4.9f), Pt, rutaEste, 1.85f, 1.5f));
            personas.Add(CrearPersona(raiz, "Assets/Prefabs/Persona.prefab", $"Persona_{piso}_AulaOeste_1",
                new Vector3(22.5f, y, -3.1f), Pt, rutaOeste, 1.15f, 3.5f));
            personas.Add(CrearPersona(raiz, "Assets/Prefabs/Persona.prefab", $"Persona_{piso}_AulaOeste_2",
                new Vector3(22.5f, y, -5.9f), Pt, rutaOeste, 2.05f, 2.0f));
        }

        PersonasEnAulas(Y_P1, "P1");
        PersonasEnAulas(Y_P2, "P2");
        PersonasEnAulas(Y_P3, "P3");
        PersonasEnAulas(Y_P4, "P4");

        // Dos personas dentro del Aula Grande del P4 (el aula inicial).
        var rutaGrandeOeste = CrearRuta(rutas.transform, "Ruta_P4_AulaGrandeOeste", Y_P4,
            new Vector2(23.0f, -30.5f), new Vector2(24.2f, -28.6f), new Vector2(22.4f, -31.8f));
        var rutaGrandeEste = CrearRuta(rutas.transform, "Ruta_P4_AulaGrandeEste", Y_P4,
            new Vector2(31.0f, -30.5f), new Vector2(30.0f, -28.6f), new Vector2(31.6f, -31.8f));
        personas.Add(CrearPersona(raiz, "Assets/Prefabs/Persona.prefab", "Persona_P4_AulaGrande_1",
            new Vector3(23.2f, Y_P4, -29.8f), Pt, rutaGrandeOeste, 1.40f, 3f));
        personas.Add(CrearPersona(raiz, "Assets/Prefabs/Persona.prefab", "Persona_P4_AulaGrande_2",
            new Vector3(31.2f, Y_P4, -30.0f), Pt, rutaGrandeEste, 1.70f, 2f));

        // Heridos rescatables.
        personas.Add(CrearPersona(raiz, "Assets/Prefabs/Persona_Rescatable.prefab", "Herido_P1_Bano",
            new Vector3(23.4f, Y_P1, 20.0f), Pt, null, 2.3f, 0f));
        personas.Add(CrearPersona(raiz, "Assets/Prefabs/Persona_Rescatable.prefab", "Herido_P2_Oficina",
            new Vector3(30.2f, Y_P2, -26.6f), Pt, null, 2.3f, 0f));
        personas.Add(CrearPersona(raiz, "Assets/Prefabs/Persona_Rescatable.prefab", "Herido_P4_AulaGrande",
            new Vector3(22.2f, Y_P4, -27.5f), Pt, null, 2.3f, 0f));

        // Desorientada en el pasillo del P2.
        personas.Add(CrearPersona(raiz, "Assets/Prefabs/Persona_Desorientada.prefab", "Desorientada_P2",
            new Vector3(27f, Y_P2, -16f), Pt, null, 1.2f, 0f, 1.8f, 42f));

        // Las personas no deben hornearse dentro del NavMesh: van a la capa
        // Interactuable (8), igual que las puertas y las señales.
        foreach (var tr in raiz.GetComponentsInChildren<Transform>(true))
            tr.gameObject.layer = 8;

        // ---------- NAVMESH ----------
        var superficie = Object.FindFirstObjectByType<NavMeshSurface>();
        if (superficie == null) { Debug.LogError("Falta NavMeshSurface"); EditorApplication.Exit(1); }
        var soSup = new SerializedObject(superficie);
        // Capa 0 (geometría generada del edificio) + capa 6 (prefabs y exterior).
        soSup.FindProperty("m_LayerMask").FindPropertyRelative("m_Bits").intValue = 65;
        soSup.FindProperty("m_OverrideVoxelSize").boolValue = true;
        soSup.FindProperty("m_VoxelSize").floatValue = 0.1f;
        soSup.FindProperty("m_MinRegionArea").floatValue = 1f;
        soSup.ApplyModifiedPropertiesWithoutUndo();
        superficie.BuildNavMesh();

        EditorSceneManager.MarkSceneDirty(escena);
        bool guardada = EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets();
        bool ok = guardada && personas.TrueForAll(p => p != null);
        Debug.Log($"CONSTRUIR_PERSONAS {(ok ? "PASS" : "FAIL")} guardada={guardada} personas={personas.Count} " +
                  $"navmesh={superficie.navMeshData != null}");
        EditorApplication.Exit(ok ? 0 : 1);
    }

    public static void Verificar()
    {
        var escena = EditorSceneManager.OpenScene(EscenaRuta, OpenSceneMode.Single);
        bool ok = true;
        var d = new StringBuilder();

        var personas = Object.FindObjectsByType<PersonaEvacuando>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int rescatables = 0, desorientadas = 0, normales = 0, conRuta = 0, sinPunto = 0, agentes = 0;
        var porPiso = new Dictionary<string, int>();
        var sinNavMesh = new List<string>();

        foreach (var p in personas)
        {
            if (p.Tipo == TipoPersona.Rescatable) rescatables++;
            else if (p.Tipo == TipoPersona.Desorientada) desorientadas++;
            else normales++;

            var so = new SerializedObject(p);
            if (so.FindProperty("puntosPatrulla").arraySize >= 2) conRuta++;
            if (so.FindProperty("puntoEncuentro").objectReferenceValue == null) sinPunto++;
            if (p.GetComponent<NavMeshAgent>() != null) agentes++;

            float y = p.transform.position.y;
            string piso = y < -2f ? "PB" : y < 1f ? "P1" : y < 4f ? "P2" : y < 7f ? "P3" : "P4";
            porPiso.TryGetValue(piso, out int n);
            porPiso[piso] = n + 1;

            if (!NavMesh.SamplePosition(p.transform.position, out var hit, 2f, NavMesh.AllAreas))
                sinNavMesh.Add(p.name + "(sin muestra)");
            else if (Mathf.Abs(hit.position.y - p.transform.position.y) > 0.6f)
                sinNavMesh.Add($"{p.name}(y{hit.position.y:F2} vs {p.transform.position.y:F2})");
        }

        d.Append($"personas={personas.Length} normales={normales} rescatables={rescatables} desorientadas={desorientadas} ");
        d.Append($"conRuta={conRuta} sinPunto={sinPunto} agentes={agentes} ");
        d.Append("pisos=" + string.Join(",", porPiso) + " ");
        if (sinNavMesh.Count > 0) d.Append("sinNavMesh=" + string.Join(";", sinNavMesh) + " ");
        if (personas.Length != 38 || rescatables != 3 || desorientadas != 1 || normales != 34
            || conRuta != 34 || sinPunto != 0 || agentes != 38 || sinNavMesh.Count > 0) ok = false;
        foreach (var piso in new[] { "PB", "P1", "P2", "P3", "P4" })
            if (!porPiso.ContainsKey(piso) || porPiso[piso] < 5) { ok = false; d.Append($"pisoFlojo:{piso} "); }

        // Rutas completas hasta el punto de encuentro desde cada persona.
        var destino = GameObject.Find("PuntoEncuentro").transform.position;
        var filtro = new NavMeshQueryFilter { agentTypeID = 0, areaMask = NavMesh.AllAreas };
        int rutasOk = 0;
        var fallos = new List<string>();
        foreach (var p in personas)
        {
            if (!NavMesh.SamplePosition(p.transform.position, out var desde, 2f, NavMesh.AllAreas)) continue;
            if (!NavMesh.SamplePosition(destino, out var hasta, 2f, NavMesh.AllAreas)) continue;
            var camino = new NavMeshPath();
            if (NavMesh.CalculatePath(desde.position, hasta.position, filtro, camino)
                && camino.status == NavMeshPathStatus.PathComplete)
                rutasOk++;
            else
                fallos.Add($"{p.name}({camino.status})");
        }
        d.Append($"rutasOk={rutasOk}/{personas.Length} ");
        if (rutasOk < personas.Length - 1) { ok = false; d.Append("fallos=" + string.Join(";", fallos) + " "); }

        // Personas dentro de aulas: deben verse patrullando en las aulas comunes
        // y en el Aula Grande antes de la alarma.
        int enAulas = 0;
        foreach (var p in personas)
        {
            var pos = p.transform.position;
            bool dentro = false;
            foreach (var nombrePiso in new[] { "PISO1", "PISO2", "PISO3", "PISO4" })
            {
                var piso = GameObject.Find(nombrePiso);
                if (piso == null) continue;
                foreach (Transform h in piso.transform)
                {
                    string pf = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(h.gameObject);
                    if (pf != "Assets/Prefabs/Aula.prefab" && pf != "Assets/Prefabs/Aula_PizarraNorte.prefab") continue;
                    var pr = h.Find("Piso");
                    var r = pr != null ? pr.GetComponent<Renderer>() : null;
                    if (r == null) continue;
                    var b = r.bounds;
                    if (pos.x >= b.min.x && pos.x <= b.max.x && pos.z >= b.min.z && pos.z <= b.max.z
                        && Mathf.Abs(pos.y - b.max.y) < 0.5f) dentro = true;
                }
                foreach (Transform h in piso.transform)
                {
                    if (!h.name.StartsWith("Piso_AulaGrande_")) continue;
                    var r = h.GetComponent<Renderer>();
                    if (r == null) continue;
                    var b = r.bounds;
                    if (pos.x >= b.min.x && pos.x <= b.max.x && pos.z >= b.min.z && pos.z <= b.max.z
                        && Mathf.Abs(pos.y - b.max.y) < 0.5f) dentro = true;
                }
            }
            if (dentro) enAulas++;
        }
        d.Append($"enAulas={enAulas} ");
        if (enAulas < 18) ok = false;

        // Cobertura por piso y salida de emergencia del este.
        NavMeshHit muestra;
        bool pisoPB = NavMesh.SamplePosition(new Vector3(27f, -3f, -28f), out muestra, 1.5f, NavMesh.AllAreas);
        bool pisoP4 = NavMesh.SamplePosition(new Vector3(27f, 9f, -28f), out muestra, 1.5f, NavMesh.AllAreas);
        bool escapatoria = NavMesh.SamplePosition(new Vector3(38f, -3f, -5f), out muestra, 2f, NavMesh.AllAreas);
        var caminoEmergencia = new NavMeshPath();
        bool rutaEmergencia = NavMesh.CalculatePath(new Vector3(31f, -3f, -5f), new Vector3(38f, -3f, -5f), filtro, caminoEmergencia)
                              && caminoEmergencia.status == NavMeshPathStatus.PathComplete;
        d.Append($"coberturaPB={pisoPB} coberturaP4={pisoP4} escapatoriaEste={escapatoria} rutaEmergencia={rutaEmergencia} ");
        if (!pisoPB || !pisoP4 || !escapatoria || !rutaEmergencia) ok = false;

        var superficie = Object.FindFirstObjectByType<NavMeshSurface>();
        var soSup = new SerializedObject(superficie);
        int mascara = soSup.FindProperty("m_LayerMask").FindPropertyRelative("m_Bits").intValue;
        d.Append($"mascara={mascara} voxel={soSup.FindProperty("m_VoxelSize").floatValue:F2} override={soSup.FindProperty("m_OverrideVoxelSize").boolValue} ");
        if (mascara != 65 || Mathf.Abs(soSup.FindProperty("m_VoxelSize").floatValue - 0.1f) > 0.001f) ok = false;

        Debug.Log("VERIFICAR_PERSONAS " + (ok ? "PASS" : "FAIL") + " " + d);
        EditorApplication.Exit(ok ? 0 : 1);
    }
}
