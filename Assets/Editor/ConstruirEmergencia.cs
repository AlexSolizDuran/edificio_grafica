using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Paso 2b: puesta en escena de la emergencia en ficct_v1.
//  - 7 fuegos (5 pequeños y 2 grandes).
//  - 3 extintores recogibles.
//  - Escombro que bloquea la ruta principal a los 90 s.
//  - 10 señales de salida con Shader Graph.
//  - Luces normales (se apagan con la alarma) y de emergencia.
//  - DirectorEmergencia que enciende humo, luces y señales.
//  - Conexión de todo con GestorEmergencia y LucesAlarma.
public static class ConstruirEmergencia
{
    const string EscenaRuta = "Assets/ficct_v1.unity";
    const float Y_PB = -3f, Y_P1 = 0f, Y_P2 = 3f, Y_P3 = 6f, Y_P4 = 9f;
    const int CapaInteractuable = 8;

    static GameObject Raiz(Transform padre, string nombre)
    {
        var previa = padre.Find(nombre);
        if (previa != null) Object.DestroyImmediate(previa.gameObject);
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        return go;
    }

    static GameObject Instanciar(string rutaPrefab, Transform padre, string nombre, Vector3 pos, float yaw = 0f)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
        if (prefab == null) { Debug.LogError("Falta prefab " + rutaPrefab); return null; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        go.name = nombre;
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        return go;
    }

    static GameObject CrearFuego(Transform padre, string nombre, Vector3 pos, TamanioFuego tamanio, float escalaFinal = 1.7f)
    {
        var go = Instanciar("Assets/Prefabs/Fuego.prefab", padre, nombre, pos);
        if (go == null) return null;
        var fuego = go.GetComponent<Fuego>();
        var so = new SerializedObject(fuego);
        so.FindProperty("tamanio").enumValueIndex = (int)tamanio;
        so.FindProperty("escalaFinal").floatValue = escalaFinal;
        so.FindProperty("obstaculo").objectReferenceValue = go.GetComponent<NavMeshObstacle>();
        so.ApplyModifiedPropertiesWithoutUndo();
        // El fuego no debe recortar el NavMesh al hornear: su obstáculo se
        // activa solo cuando se enciende. Todo el prefab va a la capa
        // interactuable para que tampoco aporte geometría al bake.
        var obstaculo = go.GetComponent<NavMeshObstacle>();
        if (obstaculo != null) obstaculo.enabled = false;
        foreach (var tr in go.GetComponentsInChildren<Transform>(true))
            tr.gameObject.layer = CapaInteractuable;
        return go;
    }

    static GameObject CrearLuz(Transform padre, string nombre, Vector3 pos, Color color, float intensidad, float rango, float yaw = 0f)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
        var luz = go.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = color;
        luz.intensity = intensidad;
        luz.range = rango;
        luz.shadows = LightShadows.None;
        luz.renderMode = LightRenderMode.Auto;
        return go;
    }

    static GameObject CrearSenal(Transform padre, string nombre, Vector3 pos, float yaw)
    {
        var go = Instanciar("Assets/Prefabs/SenalSalida.prefab", padre, nombre, pos, yaw);
        if (go == null) return null;
        // Las señales no deben estorbar el NavMesh ni la cabeza del jugador.
        foreach (var tr in go.GetComponentsInChildren<Transform>(true))
            tr.gameObject.layer = CapaInteractuable;
        return go;
    }

    public static void Run()
    {
        var escena = EditorSceneManager.OpenScene(EscenaRuta, OpenSceneMode.Single);
        var emergencia = GameObject.Find("Emergencia");
        if (emergencia == null) { Debug.LogError("Falta Emergencia"); EditorApplication.Exit(1); }

        // Limpieza de raíces anteriores para poder repetir el paso.
        var raizFuegos = Raiz(emergencia.transform, "Fuegos");
        var raizExtintores = Raiz(emergencia.transform, "Extintores");
        var raizSenales = Raiz(emergencia.transform, "SenalesSalida");
        var raizNormales = Raiz(emergencia.transform, "LucesNormales");
        var raizEmergencia = Raiz(emergencia.transform, "LucesEmergencia");

        // ---------- FUEGOS ----------
        // OJO: el orden de esta lista manda en la propagación (ver igniciones
        // más abajo): SecuenciaPropagacion espera en orden, así que los
        // tiempos deben ir en orden ascendente. El fuego del P4 va primero
        // (0 s): se enciende al sonar la alarma y está en el rincón junto a
        // la puerta del aula de cómputo (puerta en z=7.9), donde se ve nada
        // más entrar y no tapa escritorios ni el pasillo central. Antes
        // estaba en el rincón opuesto (z=-0.2), tapado por los escritorios.
        var fuegos = new List<GameObject>
        {
            CrearFuego(raizFuegos.transform, "Fuego_P4_AulaComputo", new Vector3(33.5f, Y_P4, 7.5f),  TamanioFuego.Pequeno, 1.7f),
            // Fuego del baño del P1 en el umbral de su puerta, del lado del
            // aula contigua (z=16.6): visible al acercarse y, con su
            // obstáculo, el herido (23.4,0,20) no puede salir hasta apagarlo.
            CrearFuego(raizFuegos.transform, "Fuego_P1_Bano_Puerta", new Vector3(24.6f, Y_P1, 16.6f), TamanioFuego.Pequeno, 1.5f),
            CrearFuego(raizFuegos.transform, "Fuego_P2_Oficina_Mision", new Vector3(31.5f, Y_P2, -27.0f), TamanioFuego.Pequeno, 1.5f),
            CrearFuego(raizFuegos.transform, "Fuego_P2_AulaOeste",   new Vector3(20.7f, Y_P2, -1.4f),  TamanioFuego.Grande, 2.1f),
            CrearFuego(raizFuegos.transform, "Fuego_PB_Escalera",    new Vector3(25.7f, Y_PB, -20.8f), TamanioFuego.Pequeno, 1.4f),
            CrearFuego(raizFuegos.transform, "Fuego_P1_Oficina",     new Vector3(22.5f, Y_P1, -27.0f), TamanioFuego.Pequeno, 1.6f),
            CrearFuego(raizFuegos.transform, "Fuego_P3_AulaEste",    new Vector3(33.4f, Y_P3, -18.4f), TamanioFuego.Grande, 2.1f),
        };

        // ---------- EXTINTORES ----------
        var extintores = new List<GameObject>
        {
            Instanciar("Assets/Prefabs/Extintor.prefab", raizExtintores.transform, "Extintor_PB_Biblioteca", new Vector3(31.5f, Y_PB, 5.5f), 180f),
            Instanciar("Assets/Prefabs/Extintor.prefab", raizExtintores.transform, "Extintor_P2_Pasillo",    new Vector3(26.2f, Y_P2, -19.3f), 90f),
            Instanciar("Assets/Prefabs/Extintor.prefab", raizExtintores.transform, "Extintor_P4_Pasillo",    new Vector3(26.2f, Y_P4, -19.3f), 90f),
        };

        // ---------- RUTA BLOQUEADA ----------
        var rutaPrevia = emergencia.transform.Find("RutaBloqueada");
        if (rutaPrevia != null) Object.DestroyImmediate(rutaPrevia.gameObject);
        var ruta = Instanciar("Assets/Prefabs/RutaBloqueada.prefab", emergencia.transform, "RutaBloqueada", new Vector3(27f, Y_PB, 13f));
        ruta.transform.localScale = new Vector3(1.55f, 1f, 1f);
        ruta.SetActive(false);

        // ---------- SEÑALES ----------
        // El panel del prefab mira hacia +Z; se gira según el lado del que se mira.
        var senales = new List<GameObject>
        {
            CrearSenal(raizSenales.transform, "Salida_PB_Principal",     new Vector3(27.0f, Y_PB + 2.45f, 21.70f), 180f),
            CrearSenal(raizSenales.transform, "Salida_PB_Emergencia",    new Vector3(33.75f, Y_PB + 2.45f, -5.50f), 270f),
            CrearSenal(raizSenales.transform, "Salida_PB_BibliotecaSur", new Vector3(26.5f, Y_PB + 2.45f, -19.08f), 180f),
            CrearSenal(raizSenales.transform, "Salida_PB_BibliotecaNorte", new Vector3(27.5f, Y_PB + 2.45f, 8.08f), 0f),
            CrearSenal(raizSenales.transform, "Salida_PB_BibliotecaEste", new Vector3(33.72f, Y_PB + 2.45f, -2.80f), 270f),
            CrearSenal(raizSenales.transform, "Salida_P1_Escalera",      new Vector3(25.05f, Y_P1 + 2.35f, -20.50f), 90f),
            CrearSenal(raizSenales.transform, "Salida_P2_Escalera",      new Vector3(25.05f, Y_P2 + 2.35f, -20.50f), 90f),
            CrearSenal(raizSenales.transform, "Salida_P3_Escalera",      new Vector3(25.05f, Y_P3 + 2.35f, -20.50f), 90f),
            CrearSenal(raizSenales.transform, "Salida_P4_Escalera",      new Vector3(25.05f, Y_P4 + 2.35f, -20.50f), 90f),
            CrearSenal(raizSenales.transform, "Salida_P4_AulaGrande",    new Vector3(27.4f, Y_P4 + 2.35f, -24.62f), 180f),
        };

        // Las señales de la salida sur se ponen rojas al avisar del bloqueo.
        var senalesRutaPrincipal = new List<SenalSalidaEstado>();
        foreach (var s in senales)
        {
            if (s == null) continue;
            var estado = s.GetComponent<SenalSalidaEstado>();
            if (s.name == "Salida_PB_Emergencia" || s.name == "Salida_PB_BibliotecaEste") continue;
            senalesRutaPrincipal.Add(estado);
        }

        // ---------- LUCES NORMALES ----------
        var luzNormal = new Color(1f, 0.955f, 0.86f);
        var normales = new List<Light>();
        void Normal(string nombre, float x, float y, float z)
        {
            var go = CrearLuz(raizNormales.transform, nombre, new Vector3(x, y, z), luzNormal, 1.8f, 15f);
            normales.Add(go.GetComponent<Light>());
        }
        Normal("Luz_PB_Pasillo_Sur", 27f, Y_PB + 2.78f, -28f);
        Normal("Luz_PB_Biblioteca_1", 27f, Y_PB + 2.78f, -14f);
        Normal("Luz_PB_Biblioteca_2", 27f, Y_PB + 2.78f, -2f);
        Normal("Luz_PB_Biblioteca_3", 27f, Y_PB + 2.78f, 8f);
        Normal("Luz_PB_Pasillo_Norte", 27f, Y_PB + 2.78f, 17f);
        for (int piso = 0; piso < 4; piso++)
        {
            float y = Y_P1 + 3f * piso + 2.78f;
            Normal($"Luz_P{piso + 1}_Pasillo_Sur", 27f, y, -28f);
            Normal($"Luz_P{piso + 1}_Centro", 27f, y, -14f);
            Normal($"Luz_P{piso + 1}_Norte", 27f, y, 2f);
            Normal($"Luz_P{piso + 1}_Banos", 27f, y, 17f);
        }

        // ---------- LUCES DE EMERGENCIA ----------
        var emergentes = new List<Light>();
        GameObject EmergenciaLuz(string nombre, float x, float y, float z, float yaw = 90f)
        {
            var go = Instanciar("Assets/Prefabs/LuzEmergencia.prefab", raizEmergencia.transform, nombre, new Vector3(x, y, z), yaw);
            var luz = go.GetComponentInChildren<Light>(true);
            if (luz != null)
            {
                luz.color = new Color(1f, 0.93f, 0.82f);
                luz.intensity = 2.0f;
                luz.range = 9f;
                luz.shadows = LightShadows.None;
                emergentes.Add(luz);
            }
            return go;
        }
        EmergenciaLuz("Em_PB_Escalera", 25.05f, Y_PB + 2.2f, -20.5f);
        EmergenciaLuz("Em_PB_SalidaSur", 25.05f, Y_PB + 2.2f, 18.0f);
        EmergenciaLuz("Em_PB_SalidaEste", 33.72f, Y_PB + 2.2f, -5.5f, 270f);
        for (int piso = 0; piso < 4; piso++)
        {
            float y = Y_P1 + 3f * piso + 2.2f;
            EmergenciaLuz($"Em_P{piso + 1}_Escalera", 25.05f, y, -20.5f);
            EmergenciaLuz($"Em_P{piso + 1}_Centro", 25.05f, y, -8.0f);
            EmergenciaLuz($"Em_P{piso + 1}_Norte", 25.05f, y, 15.0f);
        }

        // ---------- CONEXIONES ----------
        var gestor = emergencia.transform.Find("GestorEmergencia").GetComponent<GestorEmergencia>();
        var soGestor = new SerializedObject(gestor);
        soGestor.FindProperty("rutaBloqueada").objectReferenceValue = ruta;

        // Segundos tras la alarma, en el mismo orden que la lista de fuegos:
        // P4_Cómputo 0 y P1_Bano_Puerta 0 (ambos al sonar la alarma),
        // P2_Oficina 5, P2_AulaOeste 20, PB_Escalera 35, P1_Oficina 50,
        // P3_AulaEste 65.
        var igniciones = new[] { 0f, 0f, 5f, 20f, 35f, 50f, 65f };
        var prop = soGestor.FindProperty("propagacion");
        prop.arraySize = fuegos.Count;
        for (int i = 0; i < fuegos.Count; i++)
        {
            var el = prop.GetArrayElementAtIndex(i);
            el.FindPropertyRelative("fuego").objectReferenceValue = fuegos[i].GetComponent<Fuego>();
            el.FindPropertyRelative("segundosTrasAlarma").floatValue = igniciones[i];
        }
        soGestor.ApplyModifiedPropertiesWithoutUndo();

        var lucesAlarma = emergencia.transform.Find("LucesAlarma").GetComponent<LucesAlarma>();
        var soLuces = new SerializedObject(lucesAlarma);
        var pNormales = soLuces.FindProperty("lucesNormales");
        pNormales.arraySize = normales.Count;
        for (int i = 0; i < normales.Count; i++) pNormales.GetArrayElementAtIndex(i).objectReferenceValue = normales[i];
        var pEmerg = soLuces.FindProperty("lucesEmergencia");
        pEmerg.arraySize = emergentes.Count;
        for (int i = 0; i < emergentes.Count; i++) pEmerg.GetArrayElementAtIndex(i).objectReferenceValue = emergentes[i];
        var sol = GameObject.Find("Directional Light");
        soLuces.FindProperty("sol").objectReferenceValue = sol != null ? sol.GetComponent<Light>() : null;
        soLuces.ApplyModifiedPropertiesWithoutUndo();

        // ---------- DIRECTOR ----------
        var directorViejo = emergencia.GetComponent<DirectorEmergencia>();
        if (directorViejo != null) Object.DestroyImmediate(directorViejo);
        var director = emergencia.AddComponent<DirectorEmergencia>();
        var soDirector = new SerializedObject(director);
        soDirector.FindProperty("gestor").objectReferenceValue = gestor;
        soDirector.FindProperty("humo").objectReferenceValue = emergencia.transform.Find("HumoAmbiente").GetComponent<HumoAmbiente>();
        soDirector.FindProperty("luces").objectReferenceValue = lucesAlarma;
        var pSenales = soDirector.FindProperty("senales");
        pSenales.arraySize = senales.Count;
        for (int i = 0; i < senales.Count; i++)
            pSenales.GetArrayElementAtIndex(i).objectReferenceValue = senales[i] != null ? senales[i].GetComponent<SenalSalidaEstado>() : null;
        var pRuta = soDirector.FindProperty("senalesRutaPrincipal");
        pRuta.arraySize = senalesRutaPrincipal.Count;
        for (int i = 0; i < senalesRutaPrincipal.Count; i++)
            pRuta.GetArrayElementAtIndex(i).objectReferenceValue = senalesRutaPrincipal[i];
        soDirector.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(escena);
        bool guardada = EditorSceneManager.SaveScene(escena);
        bool ok = guardada && fuegos.TrueForAll(f => f != null) && senales.TrueForAll(s => s != null)
                  && extintores.TrueForAll(e => e != null);
        Debug.Log($"CONSTRUIR_EMERGENCIA {(ok ? "PASS" : "FAIL")} guardada={guardada} fuegos={fuegos.Count} " +
                  $"extintores={extintores.Count} senales={senales.Count} normales={normales.Count} emergencia={emergentes.Count}");
        EditorApplication.Exit(ok ? 0 : 1);
    }

    public static void Verificar()
    {
        var escena = EditorSceneManager.OpenScene(EscenaRuta, OpenSceneMode.Single);
        bool ok = true;
        string d = "";

        var emergencia = GameObject.Find("Emergencia");
        if (emergencia == null) { Debug.Log("VERIFICAR_EMERGENCIA FAIL sin Emergencia"); EditorApplication.Exit(1); }

        var fuegos = Object.FindObjectsByType<Fuego>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int pequenos = 0, grandes = 0, conObstaculo = 0;
        foreach (var f in fuegos)
        {
            var so = new SerializedObject(f);
            int t = so.FindProperty("tamanio").enumValueIndex;
            if (t == 0) pequenos++; else grandes++;
            if (so.FindProperty("obstaculo").objectReferenceValue != null) conObstaculo++;
        }
        d += $"fuegos={fuegos.Length}(p{pequenos}/g{grandes}) obs={conObstaculo} ";
        if (fuegos.Length != 7 || pequenos != 5 || grandes != 2 || conObstaculo != 7) ok = false;

        var extintores = Object.FindObjectsByType<ExtintorRecogible>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        d += $"extintores={extintores.Length} ";
        if (extintores.Length != 3) ok = false;

        var ruta = emergencia.transform.Find("RutaBloqueada");
        bool rutaOk = ruta != null && !ruta.gameObject.activeSelf && ruta.GetComponent<NavMeshObstacle>() != null
                      && Mathf.Abs(ruta.localScale.x - 1.55f) < 0.01f;
        d += $"ruta={(ruta != null)} inactiva={(ruta != null && !ruta.gameObject.activeSelf)} ";
        if (!rutaOk) ok = false;

        var senales = Object.FindObjectsByType<SenalSalidaEstado>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        d += $"senales={senales.Length} ";
        if (senales.Length != 10) ok = false;

        var gestor = emergencia.transform.Find("GestorEmergencia").GetComponent<GestorEmergencia>();
        var soGestor = new SerializedObject(gestor);
        int prop = soGestor.FindProperty("propagacion").arraySize;
        bool refsFuego = true;
        for (int i = 0; i < prop; i++)
            if (soGestor.FindProperty("propagacion").GetArrayElementAtIndex(i).FindPropertyRelative("fuego").objectReferenceValue == null)
                refsFuego = false;
        var rutaRef = soGestor.FindProperty("rutaBloqueada").objectReferenceValue;
        d += $"propagacion={prop} refsFuego={refsFuego} rutaRef={(rutaRef != null)} ";
        if (prop != 7 || !refsFuego || rutaRef == null) ok = false;

        var lucesAlarma = emergencia.transform.Find("LucesAlarma").GetComponent<LucesAlarma>();
        var soLuces = new SerializedObject(lucesAlarma);
        int normales = soLuces.FindProperty("lucesNormales").arraySize;
        int emergentes = soLuces.FindProperty("lucesEmergencia").arraySize;
        int balizas = soLuces.FindProperty("luces").arraySize;
        bool sol = soLuces.FindProperty("sol").objectReferenceValue != null;
        d += $"normales={normales} emergentes={emergentes} balizas={balizas} sol={sol} ";
        if (normales != 21 || emergentes != 15 || balizas < 2 || !sol) ok = false;

        var director = emergencia.GetComponent<DirectorEmergencia>();
        d += $"director={(director != null)} ";
        if (director != null)
        {
            var soD = new SerializedObject(director);
            int s = soD.FindProperty("senales").arraySize;
            int rp = soD.FindProperty("senalesRutaPrincipal").arraySize;
            d += $"dirSenales={s} rutaPrincipal={rp} ";
            if (s != 10 || rp != 8) ok = false;
        }
        else ok = false;

        // Las señales de emergencia no deben quedar marcadas como ruta principal.
        var senalEmergencia = GameObject.Find("Emergencia/SenalesSalida/Salida_PB_Emergencia");
        d += $"senalEmergencia={(senalEmergencia != null)} ";

        Debug.Log("VERIFICAR_EMERGENCIA " + (ok ? "PASS" : "FAIL") + " " + d);
        EditorApplication.Exit(ok ? 0 : 1);
    }
}
