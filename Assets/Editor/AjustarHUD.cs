using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Ajusta el HUD de ficct_v1 para que las misiones no se solapen con la
// barra de vida y todo se lea mejor:
//  - Barra de vida grande (420x40) arriba a la izquierda, con contador
//    numérico (TextoVida, cableado a SaludJugador.textoVida) a su derecha.
//  - Texto de objetivos arriba a la derecha (ancla (1,1)), fuente 25:
//    lados opuestos, imposible que pisen la barra de vida.
//  - Panel de resultados más grande (720x520) con letras mayores:
//    título 50, líneas 30, detalle 25, botón 28.
// Idempotente: se puede re-ejecutar las veces que haga falta.
public static class AjustarHUD
{
    const string EscenaRuta = "Assets/ficct_v1.unity";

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
        if (hud == null || salud == null) { Debug.LogError("Falta HUD o SaludJugador"); EditorApplication.Exit(1); }

        // ---------- Barra de vida (arriba-izquierda, más grande) ----------
        var barraT = hud.Find("BarraVida");
        var barra = barraT.GetComponent<RectTransform>();
        Fijar(barra, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(420f, 40f));

        // ---------- Contador numérico de vida (misma fila, a la derecha) ----------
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

        // ---------- Objetivos/misiones (arriba-derecha: nunca sobre la vida) ----------
        var objetivos = hud.Find("TextoObjetivos");
        Fijar(objetivos.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
              new Vector2(-20f, -20f), new Vector2(560f, 130f));
        Fuente(objetivosTmp, 25f);
        objetivosTmp.alignment = TextAlignmentOptions.TopRight;

        // ---------- Prompt de interacción ("E: ...", letra grande) ----------
        var prompt = hud.Find("TextoPrompt");
        Fijar(prompt.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f),
              new Vector2(0f, 100f), new Vector2(1000f, 60f));
        Fuente(prompt.GetComponent<TMP_Text>(), 34f);

        // ---------- Panel de fin de partida (más grande, letras mayores) ----------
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

        EditorSceneManager.MarkSceneDirty(escena);
        bool ok = EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets();
        Debug.Log($"AJUSTAR_HUD {(ok ? "PASS" : "FAIL")} barra=420x40 contador=30 objetivos=25 prompt=34 panel=720x520 titulo=50 lineas=30 detalle=25");
        EditorApplication.Exit(ok ? 0 : 1);
    }

    public static void Verificar()
    {
        EditorSceneManager.OpenScene(EscenaRuta, OpenSceneMode.Single);
        var hud = BuscarRaizHUD();
        var salud = Object.FindFirstObjectByType<SaludJugador>();
        if (hud == null || salud == null) { Debug.Log("VERIFICAR_HUD FAIL sin HUD/Salud"); EditorApplication.Exit(1); }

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
        // Sin solape por construcción: vida anclada a la izquierda, objetivos a la derecha.
        Comprobar(barra.anchorMax.x < 0.01f && objetivosT.GetComponent<RectTransform>().anchorMin.x > 0.99f,
                  $"ladosOpuestos barra[maxX]={barra.anchorMax.x} obj[minX]={objetivosT.GetComponent<RectTransform>().anchorMin.x}");
        Comprobar(objetivos.fontSize >= 24f, $"objFuente={objetivos.fontSize}");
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
        Comprobar(promptTmp.fontSize >= 30f, $"prompt={promptTmp.fontSize}");

        Debug.Log("VERIFICAR_HUD " + (ok ? "PASS" : "FAIL") + " " + d);
        EditorApplication.Exit(ok ? 0 : 1);
    }
}
