using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Ajustes de HUD e interacción en Assets/Scenes/ficct_v1.unity:
//  - Barra de vida grande (420x40) arriba-izquierda con contador numérico
//    (TextoVida cableado a SaludJugador.textoVida).
//  - Objetivos arriba-derecha (nunca sobre la vida), fuente 32.
//  - Prompt de acción ("E: ...") en amarillo, fuente 34, centrado abajo.
//  - Alcance de interacción 5.5 m (rescate con E y recogida de extintor).
//  - Panel de resultados 720x520, letras grandes.
//  - Área segura (PuntoEncuentro) en verde con material propio.
// Idempotente.
public static class AjustarHUD
{
    const string EscenaRuta = "Assets/Scenes/ficct_v1.unity";
    const string RutaMatSeguro = "Assets/Materiales/Mat_PuntoSeguro.mat";

    static Transform BuscarRaizHUD()
    {
        var hud = GameObject.Find("HUD");
        if (hud != null) return hud.transform;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name == "HUD" && t.parent == null) return t;
        return null;
    }

    static void Fijar(RectTransform rt, Vector2 ancla, Vector2 pivote, Vector2 pos, Vector2 tam)
    {
        rt.anchorMin = ancla;
        rt.anchorMax = ancla;
        rt.pivot = pivote;
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
    }

    static void Fuente(TMP_Text texto, float tam)
    {
        texto.enableAutoSizing = false;
        texto.fontSize = tam;
    }

    public static void Run()
    {
        var escena = EditorSceneManager.OpenScene(EscenaRuta, OpenSceneMode.Single);
        var hud = BuscarRaizHUD();
        var salud = Object.FindFirstObjectByType<SaludJugador>();
        var inter = Object.FindFirstObjectByType<InteractuadorJugador>();
        if (hud == null || salud == null || inter == null) { Debug.LogError("Falta HUD, SaludJugador o InteractuadorJugador"); EditorApplication.Exit(1); }

        var soInter0 = new SerializedObject(inter);
        float distanciaAntes = soInter0.FindProperty("distanciaInteractuar").floatValue;

        // ---------- Barra de vida (arriba-izquierda, más grande) ----------
        var barraT = hud.Find("BarraVida");
        var barra = barraT.GetComponent<RectTransform>();
        Fijar(barra, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(420f, 40f));

        // ---------- Contador numérico de vida ----------
        var objetivosTmp = hud.Find("TextoObjetivos").GetComponent<TMP_Text>();
        var contadorT = hud.Find("TextoVida");
        if (contadorT == null)
        {
            var go = new GameObject("TextoVida", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(hud, false);
            go.transform.SetSiblingIndex(barraT.GetSiblingIndex() + 1);
            contadorT = go.transform;
        }
        var contador = contadorT.GetComponent<TMP_Text>();
        contador.font = objetivosTmp.font;
        contador.enableAutoSizing = false;
        contador.fontSize = 30f;
        contador.alignment = TextAlignmentOptions.Left;
        contador.color = Color.white;
        contador.raycastTarget = false;
        contador.text = "100";
        Fijar(contadorT.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
              new Vector2(455f, -20f), new Vector2(90f, 40f));

        var soSalud = new SerializedObject(salud);
        soSalud.FindProperty("textoVida").objectReferenceValue = contador;
        soSalud.ApplyModifiedPropertiesWithoutUndo();

        // ---------- Objetivos/misiones (arriba-derecha, fuente grande) ----------
        var objetivos = hud.Find("TextoObjetivos");
        Fijar(objetivos.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
              new Vector2(-20f, -20f), new Vector2(640f, 170f));
        Fuente(objetivosTmp, 32f);
        objetivosTmp.alignment = TextAlignmentOptions.TopRight;

        // ---------- Prompt de acción en amarillo ----------
        var prompt = hud.Find("TextoPrompt");
        Fijar(prompt.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f),
              new Vector2(0f, 100f), new Vector2(1000f, 60f));
        var promptTmp = prompt.GetComponent<TMP_Text>();
        Fuente(promptTmp, 34f);
        promptTmp.color = new Color(1f, 0.9f, 0.25f);

        // ---------- Alcance de interacción mayor (E más fácil) ----------
        var soInter = new SerializedObject(inter);
        soInter.FindProperty("distanciaInteractuar").floatValue = 5.5f;
        soInter.ApplyModifiedPropertiesWithoutUndo();

        // ---------- Panel de fin de partida ----------
        var panel = hud.Find("PanelResultados");
        panel.GetComponent<RectTransform>().sizeDelta = new Vector2(720f, 520f);

        void Linea(string nombre, float y, float ancho, float alto, float fuente)
        {
            var t = panel.Find(nombre);
            Fijar(t.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                  new Vector2(0f, y), new Vector2(ancho, alto));
            Fuente(t.GetComponent<TMP_Text>(), fuente);
        }
        Linea("Titulo", -65f, 660f, 70f, 50f);
        Linea("Tiempo", -150f, 660f, 50f, 30f);
        Linea("Salvadas", -205f, 660f, 50f, 30f);
        Linea("Misiones", -260f, 660f, 50f, 30f);
        Linea("Detalle", -340f, 640f, 90f, 25f);

        var boton = panel.Find("BotonReiniciar");
        Fijar(boton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f),
              new Vector2(0f, 50f), new Vector2(260f, 60f));
        Fuente(boton.Find("Texto").GetComponent<TMP_Text>(), 28f);

        // ---------- Área segura en verde ----------
        var mat = AssetDatabase.LoadAssetAtPath<Material>(RutaMatSeguro);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, RutaMatSeguro);
        }
        mat.color = new Color(0.15f, 0.85f, 0.3f);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.SetColor("_EmissionColor", new Color(0.08f, 0.45f, 0.12f));
            mat.EnableKeyword("_EMISSION");
        }
        EditorUtility.SetDirty(mat);

        var punto = GameObject.Find("PuntoEncuentro");
        string matAntes = punto != null && punto.GetComponentInChildren<Renderer>(true) != null
            ? punto.GetComponentInChildren<Renderer>(true).sharedMaterial?.name ?? "null"
            : "sin renderer";
        int pintados = 0;
        if (punto != null)
        {
            var rends = punto.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0)
            {
                // El punto era un marcador invisible: se crea el disco verde
                // del área segura (radio 3 m = radio de llegada), sin collider.
                var disco = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                disco.name = "DiscoSeguro";
                disco.transform.SetParent(punto.transform, false);
                disco.transform.localPosition = new Vector3(0f, 0.08f, 0f);
                disco.transform.localScale = new Vector3(12f, 0.05f, 12f);
                var colDisco = disco.GetComponent<Collider>();
                if (colDisco != null) Object.DestroyImmediate(colDisco);
                disco.GetComponent<Renderer>().sharedMaterial = mat;
                pintados = 1;
            }
            else
            {
                foreach (var r in rends)
                {
                    r.sharedMaterial = mat;
                    pintados++;
                }
            }
        }

        EditorSceneManager.MarkSceneDirty(escena);
        bool ok = EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets();
        Debug.Log($"AJUSTAR_HUD {(ok ? "PASS" : "FAIL")} objetivos=32 promptAmarillo=si distancia={distanciaAntes}->5.5 " +
                  $"puntoSeguro=verde renderers={pintados} matAntes={matAntes}");
        EditorApplication.Exit(ok ? 0 : 1);
    }

    public static void Verificar()
    {
        EditorSceneManager.OpenScene(EscenaRuta, OpenSceneMode.Single);
        var hud = BuscarRaizHUD();
        var salud = Object.FindFirstObjectByType<SaludJugador>();
        var inter = Object.FindFirstObjectByType<InteractuadorJugador>();
        if (hud == null || salud == null || inter == null) { Debug.Log("VERIFICAR_HUD FAIL sin HUD/Salud/Interactuador"); EditorApplication.Exit(1); }

        var barra = hud.Find("BarraVida").GetComponent<RectTransform>();
        var contadorT = hud.Find("TextoVida");
        var objetivosT = hud.Find("TextoObjetivos");
        var objetivos = objetivosT.GetComponent<TMP_Text>();
        var panel = hud.Find("PanelResultados");
        var panelRt = panel.GetComponent<RectTransform>().rect;

        bool ok = true;
        string d = "";
        void Comprobar(bool condicion, string detalle)
        {
            if (!condicion) ok = false;
            d += detalle + " ";
        }

        Comprobar(Mathf.Abs(barra.sizeDelta.x - 420f) < 0.5f && Mathf.Abs(barra.sizeDelta.y - 40f) < 0.5f,
                  $"barra={barra.sizeDelta}");
        Comprobar(contadorT != null, $"contador={(contadorT != null)}");
        if (contadorT != null)
        {
            var c = contadorT.GetComponent<TMP_Text>();
            Comprobar(c.fontSize >= 28f, $"contadorFuente={c.fontSize}");
            var soS = new SerializedObject(salud);
            Comprobar(soS.FindProperty("textoVida").objectReferenceValue != null, "contadorCableado=True");
        }
        Comprobar(barra.anchorMax.x < 0.01f && objetivosT.GetComponent<RectTransform>().anchorMin.x > 0.99f,
                  $"ladosOpuestos barra[maxX]={barra.anchorMax.x} obj[minX]={objetivosT.GetComponent<RectTransform>().anchorMin.x}");
        Comprobar(objetivos.fontSize >= 30f, $"objFuente={objetivos.fontSize}");
        Comprobar(Mathf.Abs(panelRt.width - 720f) < 0.5f && Mathf.Abs(panelRt.height - 520f) < 0.5f,
                  $"panel={panelRt.width}x{panelRt.height}");

        float F(string nombre) => panel.Find(nombre).GetComponent<TMP_Text>().fontSize;
        Comprobar(F("Titulo") >= 48f, $"titulo={F("Titulo")}");
        Comprobar(F("Tiempo") >= 28f && F("Salvadas") >= 28f && F("Misiones") >= 28f,
                  $"lineas={F("Tiempo")}/{F("Salvadas")}/{F("Misiones")}");
        Comprobar(F("Detalle") >= 24f, $"detalle={F("Detalle")}");
        Comprobar(panel.Find("BotonReiniciar/Texto").GetComponent<TMP_Text>().fontSize >= 26f,
                  $"boton={panel.Find("BotonReiniciar/Texto").GetComponent<TMP_Text>().fontSize}");

        var promptTmp = hud.Find("TextoPrompt").GetComponent<TMP_Text>();
        Color pc = promptTmp.color;
        Comprobar(promptTmp.fontSize >= 30f && pc.r > 0.8f && pc.g > 0.7f && pc.b < 0.5f,
                  $"prompt={promptTmp.fontSize} color=({pc.r:F2},{pc.g:F2},{pc.b:F2})");

        var soI = new SerializedObject(inter);
        float dist = soI.FindProperty("distanciaInteractuar").floatValue;
        Comprobar(dist >= 5f, $"distancia={dist}");

        var punto = GameObject.Find("PuntoEncuentro");
        bool verde = false;
        string matNombre = "null";
        if (punto != null)
        {
            var rend = punto.GetComponentInChildren<Renderer>(true);
            if (rend != null && rend.sharedMaterial != null)
            {
                matNombre = rend.sharedMaterial.name;
                Color c = rend.sharedMaterial.color;
                verde = c.g > c.r && c.g > c.b && c.g > 0.5f;
                d += $"puntoColor=({c.r:F2},{c.g:F2},{c.b:F2}) ";
            }
        }
        Comprobar(verde, $"puntoVerde={verde} mat={matNombre}");

        Debug.Log("VERIFICAR_HUD " + (ok ? "PASS" : "FAIL") + " " + d);
        EditorApplication.Exit(ok ? 0 : 1);
    }
}
