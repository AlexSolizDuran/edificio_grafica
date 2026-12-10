using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Paso 1: trae el sistema de juego de Escenario_Recuperado a ficct_v1.
//  - Mueve Directional Light, Global Volume, Jugador, Emergencia, HUD,
//    EventSystem y Navegacion.
//  - Borra la camara y la luz duplicadas de ficct_v1 y los fuegos de prueba.
//  - Deja al jugador en el aula grande del P4.
public static class FusionarEscena
{
    static readonly string[] RaicesJuego =
    {
        "Directional Light", "Global Volume", "Jugador", "Emergencia",
        "HUD", "EventSystem", "Navegacion"
    };

    public static void Run()
    {
        var destino = EditorSceneManager.OpenScene("Assets/ficct_v1.unity", OpenSceneMode.Single);

        // Quitar camara y luz propias de ficct_v1 (la del sistema de juego manda).
        foreach (var r in destino.GetRootGameObjects())
            if (r.name == "Main Camera" || r.name == "Directional Light")
                Object.DestroyImmediate(r);

        var origen = EditorSceneManager.OpenScene("Assets/Scenes/Escenario_Recuperado.unity", OpenSceneMode.Additive);
        var mover = new List<GameObject>();
        foreach (var r in origen.GetRootGameObjects())
            if (System.Array.IndexOf(RaicesJuego, r.name) >= 0) mover.Add(r);

        foreach (var go in mover)
            SceneManager.MoveGameObjectToScene(go, destino);
        EditorSceneManager.SaveScene(destino);
        EditorSceneManager.CloseScene(origen, true);

        // --- Ajustes sobre lo traido ---
        var jugador = GameObject.Find("Jugador");
        var controlador = jugador.GetComponent<CharacterController>();
        controlador.radius = 0.32f;
        // P4, pasillo este del aula grande, mirando al norte (hacia la puerta).
        jugador.transform.position = new Vector3(32.5f, 9.0f, -33.0f);
        jugador.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

        // Limites de seguridad para todo el escenario (edificio + patio).
        var limite = jugador.GetComponent<LimiteEscenario>();
        var soLim = new SerializedObject(limite);
        soLim.FindProperty("limites").boundsValue = new Bounds(new Vector3(27f, 5f, -5f), new Vector3(38f, 26f, 82f));
        soLim.ApplyModifiedProperties();

        // Fuegos de prueba fuera; su lista de propagacion se llena despues.
        var emergencia = GameObject.Find("Emergencia");
        foreach (Transform h in emergencia.transform)
            if (h.name == "Fuego_1" || h.name == "Fuego_2")
                Object.DestroyImmediate(h.gameObject);

        var gestor = emergencia.transform.Find("GestorEmergencia").GetComponent<GestorEmergencia>();
        var soGestor = new SerializedObject(gestor);
        soGestor.FindProperty("propagacion").arraySize = 0;
        soGestor.FindProperty("rutaBloqueada").objectReferenceValue = null;
        soGestor.ApplyModifiedProperties();

        // Las dos luces rojas de alarma pasan al hall de escaleras.
        var luces = emergencia.transform.Find("LucesAlarma");
        if (luces != null)
        {
            var rojas = luces.GetComponentsInChildren<Light>(true);
            if (rojas.Length >= 1) rojas[0].transform.position = new Vector3(27f, -0.2f, -21.5f);
            if (rojas.Length >= 2) rojas[1].transform.position = new Vector3(27f, 3.0f, -21.5f);
        }

        EditorSceneManager.MarkSceneDirty(destino);
        bool guardada = EditorSceneManager.SaveScene(destino);
        Debug.Log($"FUSIONAR_ESCENA {(guardada && mover.Count == 7 ? "PASS" : "FAIL")} guardada={guardada} movidos={mover.Count}");
        EditorApplication.Exit(guardada && mover.Count == 7 ? 0 : 1);
    }

    // Limpieza puntual: borra los fuegos de prueba que hayan quedado.
    public static void LimpiarFuegos()
    {
        var escena = EditorSceneManager.OpenScene("Assets/ficct_v1.unity", OpenSceneMode.Single);
        var emergencia = GameObject.Find("Emergencia");
        var borrar = new List<GameObject>();
        foreach (Transform h in emergencia.transform)
            if (h.name == "Fuego_1" || h.name == "Fuego_2")
                borrar.Add(h.gameObject);
        foreach (var go in borrar) Object.DestroyImmediate(go);
        EditorSceneManager.MarkSceneDirty(escena);
        bool guardada = EditorSceneManager.SaveScene(escena);
        Debug.Log($"LIMPIAR_FUEGOS {(guardada ? "PASS" : "FAIL")} borrados={borrar.Count}");
        EditorApplication.Exit(guardada ? 0 : 1);
    }

    public static void Verificar()
    {
        var escena = EditorSceneManager.OpenScene("Assets/ficct_v1.unity", OpenSceneMode.Single);
        bool ok = true;
        string d = "";

        var raices = new List<string>();
        foreach (var r in escena.GetRootGameObjects()) raices.Add(r.name);
        d += "raices=" + string.Join(",", raices) + " ";
        foreach (var n in new[] { "Jugador", "Emergencia", "HUD", "EventSystem", "Navegacion", "Directional Light", "Global Volume" })
            if (!raices.Contains(n)) { ok = false; d += $"falta:{n} "; }
        if (raices.Contains("Main Camera")) { ok = false; d += "camaraDuplicada "; }
        if (raices.Contains("Edificio")) { ok = false; d += "edificioPrueba "; }

        var jugador = GameObject.Find("Jugador");
        var cc = jugador.GetComponent<CharacterController>();
        bool posOk = Vector3.Distance(jugador.transform.position, new Vector3(32.5f, 9.0f, -33.0f)) < 0.01f;
        d += $"jugadorPos={jugador.transform.position} ccRadius={cc.radius:F2} posOk={posOk} ";
        if (!posOk || Mathf.Abs(cc.radius - 0.32f) > 0.01f) ok = false;
        if (jugador.transform.Find("Main Camera") == null) { ok = false; d += "sinCamaraHija "; }

        var emergencia = GameObject.Find("Emergencia");
        int fuegosPrueba = 0;
        foreach (Transform h in emergencia.transform)
            if (h.name == "Fuego_1" || h.name == "Fuego_2") fuegosPrueba++;
        d += $"fuegosPrueba={fuegosPrueba} ";
        if (fuegosPrueba != 0) ok = false;

        var gestor = emergencia.transform.Find("GestorEmergencia").GetComponent<GestorEmergencia>();
        d += $"gestor={(gestor != null)} ";
        var so = new SerializedObject(gestor);
        int prop = so.FindProperty("propagacion").arraySize;
        d += $"propagacion={prop} ";
        if (gestor == null || prop != 0) ok = false;

        var misiones = gestor.GetComponent<GestorMisiones>();
        var resultados = gestor.GetComponent<GestorResultados>();
        d += $"misiones={(misiones != null)} resultados={(resultados != null)} ";
        if (misiones == null || resultados == null) ok = false;

        var punto = GameObject.Find("PuntoEncuentro");
        d += $"punto={(punto != null)} ";
        if (punto == null) ok = false;

        var nav = Object.FindObjectOfType<Unity.AI.Navigation.NavMeshSurface>();
        d += $"navSurface={(nav != null)} ";
        if (nav == null) ok = false;

        var limite = jugador.GetComponent<LimiteEscenario>();
        var b = new SerializedObject(limite).FindProperty("limites").boundsValue;
        d += $"limites={b.center}/{b.size} ";
        if (b.size.x < 30f || b.size.z < 60f) ok = false;

        Debug.Log("VERIFICAR_FUSION " + (ok ? "PASS" : "FAIL") + " " + d);
        EditorApplication.Exit(ok ? 0 : 1);
    }
}
