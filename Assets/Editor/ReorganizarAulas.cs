using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Reorganiza el mobiliario de las aulas:
//  - Máximo 10 mesas/sillas por aula (8 conjuntos MesaConSilla).
//  - Dos columnas junto a los muros, pasillo central de ~2.4 m y zona de
//    entrada libre de 1.5 m: el aula queda accesible para cualquier persona.
//  - El Aula Grande del P4 se reduce a 10 sillas con amplias circulaciones.
public static class ReorganizarAulas
{
    const string EscenaRuta = "Assets/ficct_v1.unity";
    const string PrefabMesa = "Assets/Prefabs/MesaConSilla.prefab";
    const string PrefabComputadora = "Assets/Prefabs/Computadora.prefab";
    static readonly string[] Pisos = { "PISO1", "PISO2", "PISO3", "PISO4" };

    static bool EsAula(Transform t)
    {
        string pf = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
        return pf == "Assets/Prefabs/Aula.prefab" || pf == "Assets/Prefabs/Aula_PizarraNorte.prefab";
    }

    static Bounds HuellaAula(Transform aula)
    {
        var piso = aula.Find("Piso");
        var r = piso != null ? piso.GetComponent<Renderer>() : null;
        if (r != null) return r.bounds;
        return new Bounds(aula.position, new Vector3(5f, 0.1f, 9f));
    }

    static bool Dentro(Bounds b, Vector3 p, float margen = 0.35f)
    {
        return p.x >= b.min.x - margen && p.x <= b.max.x + margen &&
               p.z >= b.min.z - margen && p.z <= b.max.z + margen;
    }

    static void DestruirMobiliario(Transform raiz, Bounds b)
    {
        var borrar = new List<GameObject>();
        foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
        {
            if (!(t.name.StartsWith("MesaSilla_") || t.name.StartsWith("Computadora_MesaSilla_")))
                continue;
            if (Dentro(b, t.position)) borrar.Add(t.gameObject);
        }
        foreach (var go in borrar) Object.DestroyImmediate(go);
    }

    static void ReorganizarAula(Transform aula, string piso, Transform contenedor, int indice, Transform raizPiso)
    {
        Bounds b = HuellaAula(aula);
        var puerta = aula.Find("Puerta_Aula");
        var pizarra = aula.Find("Pizarra");
        float centroZ = (b.min.z + b.max.z) * 0.5f;
        float pizarraZ = pizarra != null ? pizarra.position.z : b.min.z + 0.9f;
        bool pizarraAbajo = pizarraZ < centroZ;

        bool teniaComputadoras = false;
        foreach (var t in raizPiso.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("Computadora_MesaSilla_") && Dentro(b, t.position)) teniaComputadoras = true;

        DestruirMobiliario(raizPiso, b);

        var mesaAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabMesa);
        var compAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabComputadora);
        float y = b.max.y;
        float rot = pizarraAbajo ? 0f : 180f;
        float inicio = pizarraAbajo ? b.min.z + 1.15f : b.max.z - 1.15f;
        float paso = pizarraAbajo ? 1.55f : -1.55f;
        float[] columnas = { b.min.x + 0.95f, b.max.x - 0.95f };

        int n = 1;
        for (int fila = 0; fila < 4; fila++)
        {
            for (int col = 0; col < 2; col++)
            {
                var pos = new Vector3(columnas[col], y, inicio + fila * paso);
                var mesa = (GameObject)PrefabUtility.InstantiatePrefab(mesaAsset, contenedor);
                mesa.name = $"MesaSilla_{piso}_A{indice}_{n:00}";
                mesa.transform.position = pos;
                mesa.transform.rotation = Quaternion.Euler(0f, rot, 0f);

                if (teniaComputadoras && compAsset != null)
                {
                    var comp = (GameObject)PrefabUtility.InstantiatePrefab(compAsset, contenedor);
                    comp.name = $"Computadora_MesaSilla_{piso}_A{indice}_{n:00}";
                    comp.transform.position = mesa.transform.TransformPoint(new Vector3(0f, 0.76f, -0.05f));
                    comp.transform.rotation = mesa.transform.rotation;
                }
                n++;
            }
        }
    }

    static Bounds HuellaAulaGrande(Transform piso, string sufijo)
    {
        var h = piso.Find("Piso_AulaGrande_" + sufijo);
        var r = h != null ? h.GetComponent<Renderer>() : null;
        return r != null ? r.bounds : new Bounds();
    }

    static void ReorganizarAulaGrande(Transform piso)
    {
        var sillas = new List<Transform>();
        foreach (Transform h in piso)
            if (h.name.StartsWith("Silla_AulaGrande_")) sillas.Add(h);
        sillas.Sort((a, c) => string.CompareOrdinal(a.name, c.name));

        for (int i = 10; i < sillas.Count; i++)
            Object.DestroyImmediate(sillas[i].gameObject);

        // El Aula Grande son dos salones a los lados del pasillo central.
        // Se dejan 5 sillas por salón, pegadas a la pared exterior y mirando
        // hacia el centro: el resto del aula queda totalmente libre para
        // circular, evacuar o ubicar sillas de ruedas.
        int usadas = 0;
        foreach (var sufijo in new[] { "Oeste", "Este" })
        {
            Bounds b = HuellaAulaGrande(piso, sufijo);
            if (b.size.sqrMagnitude < 1f) continue;
            bool oeste = sufijo == "Oeste";
            float x = oeste ? b.min.x + 0.8f : b.max.x - 0.8f;
            float rot = oeste ? 90f : -90f;
            for (int i = 0; i < 5 && usadas < sillas.Count; i++, usadas++)
            {
                sillas[usadas].position = new Vector3(x, b.max.y, b.max.z - 2.0f - i * 1.2f);
                sillas[usadas].rotation = Quaternion.Euler(0f, rot, 0f);
            }
        }
    }

    public static void Run()
    {
        var escena = EditorSceneManager.OpenScene(EscenaRuta, OpenSceneMode.Single);
        int aulas = 0;

        foreach (var nombrePiso in Pisos)
        {
            var piso = GameObject.Find(nombrePiso);
            if (piso == null) { Debug.LogError("Falta " + nombrePiso); EditorApplication.Exit(1); }

            var viejo = piso.transform.Find("Muebles_Aulas");
            if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
            var contenedor = new GameObject("Muebles_Aulas").transform;
            contenedor.SetParent(piso.transform, false);

            var lista = new List<Transform>();
            foreach (Transform h in piso.transform) if (EsAula(h)) lista.Add(h);
            for (int i = 0; i < lista.Count; i++)
            {
                ReorganizarAula(lista[i], nombrePiso, contenedor, i + 1, piso.transform);
                aulas++;
            }
            ReorganizarAulaGrande(piso.transform);
        }

        // El jugador aparece en el Aula Grande del P4 mirando hacia el interior
        // (antes miraba a la pared, a 1.5 m).
        var jugador = GameObject.Find("Jugador");
        if (jugador != null) jugador.transform.rotation = Quaternion.identity;

        EditorSceneManager.MarkSceneDirty(escena);
        bool ok = EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets();
        Debug.Log($"REORGANIZAR_AULAS {(ok ? "PASS" : "FAIL")} aulas={aulas} mesasPorAula=8 sillasAulaGrande=10");
        EditorApplication.Exit(ok ? 0 : 1);
    }

    public static void Verificar()
    {
        var escena = EditorSceneManager.OpenScene(EscenaRuta, OpenSceneMode.Single);
        var sb = new StringBuilder();
        var filtro = new NavMeshQueryFilter { agentTypeID = 0, areaMask = NavMesh.AllAreas };
        bool ok = true;
        int aulasOk = 0, total = 0;
        float anchoMin = 99f;

        void Comprobar(string nombre, Bounds b, Vector3 puerta, float margen)
        {
            total++;
            float y = b.max.y;
            float cx = (b.min.x + b.max.x) * 0.5f;
            float direccion = puerta.x < cx ? 1f : -1f;
            var puntos = new[]
            {
                new Vector3(cx, y + 0.1f, b.min.z + 2.4f),
                new Vector3(cx, y + 0.1f, (b.min.z + b.max.z) * 0.5f),
                new Vector3(cx, y + 0.1f, b.max.z - 2.4f),
                new Vector3(puerta.x + direccion * 1.5f, y + 0.1f, puerta.z)
            };

            bool muestras = true;
            foreach (var p in puntos)
                if (!NavMesh.SamplePosition(p, out _, 0.8f, NavMesh.AllAreas)) muestras = false;

            bool camino = false;
            var desde = new Vector3(27f, y + 0.1f, puerta.z);
            if (NavMesh.SamplePosition(desde, out var sd, 1.5f, NavMesh.AllAreas) &&
                NavMesh.SamplePosition(new Vector3(cx, y + 0.1f, (b.min.z + b.max.z) * 0.5f), out var sh, 0.8f, NavMesh.AllAreas))
            {
                var ruta = new NavMeshPath();
                camino = NavMesh.CalculatePath(sd.position, sh.position, filtro, ruta)
                         && ruta.status == NavMeshPathStatus.PathComplete;
            }

            // Ancho libre del pasillo central a media profundidad del aula.
            float corrida = 0f, mejor = 0f;
            for (float x = b.min.x + 0.2f; x <= b.max.x - 0.2f; x += 0.05f)
            {
                var p = new Vector3(x, y + 0.1f, (b.min.z + b.max.z) * 0.5f);
                if (NavMesh.SamplePosition(p, out _, 0.06f, NavMesh.AllAreas))
                {
                    corrida += 0.05f;
                    mejor = Mathf.Max(mejor, corrida);
                }
                else corrida = 0f;
            }
            anchoMin = Mathf.Min(anchoMin, mejor);

            bool aulaOk = muestras && camino && mejor >= 1.2f;
            if (aulaOk) aulasOk++;
            else ok = false;
            float dy = puerta.y - y;
            sb.AppendLine($"{nombre} muestras={muestras} camino={camino} ancho={mejor:F2} dyPuerta={dy:F2}");
        }

        foreach (var nombrePiso in Pisos)
        {
            var piso = GameObject.Find(nombrePiso);
            if (piso == null) continue;
            foreach (Transform h in piso.transform)
            {
                if (!EsAula(h)) continue;
                var p = h.Find("Puerta_Aula");
                Vector3 puerta = p != null ? p.position : h.position;
                Comprobar($"{nombrePiso}/{h.name}", HuellaAula(h), puerta, 0.35f);
            }
        }

        // Aula Grande del P4: dos salones a los lados del pasillo.
        var p4 = GameObject.Find("PISO4");
        foreach (var sufijo in new[] { "Oeste", "Este" })
        {
            var bGrande = HuellaAulaGrande(p4.transform, sufijo);
            if (bGrande.size.sqrMagnitude < 1f) continue;
            var puerta = new Vector3(sufijo == "Oeste" ? 26f : 28f, 9f, -24.5f);
            Comprobar($"PISO4/AulaGrande{sufijo}", bGrande, puerta, 0.35f);
        }

        // Conteo de mobiliario.
        int aulasExcedidas = 0;
        foreach (var nombrePiso in Pisos)
        {
            var piso = GameObject.Find(nombrePiso);
            if (piso == null) continue;
            foreach (Transform h in piso.transform)
            {
                if (!EsAula(h)) continue;
                var b = HuellaAula(h);
                int mesas = 0;
                foreach (Transform t in piso.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("MesaSilla_") && Dentro(b, t.position)) mesas++;
                if (mesas > 10) { aulasExcedidas++; ok = false; }
            }
            int sillasGrande = 0;
            foreach (Transform t in piso.transform)
                if (t.name.StartsWith("Silla_AulaGrande_")) sillasGrande++;
            if (nombrePiso == "PISO4" && sillasGrande > 10) { aulasExcedidas++; ok = false; }
        }

        Debug.Log("VERIFICAR_AULAS " + (ok ? "PASS" : "FAIL") +
                  $" aulasAccesibles={aulasOk}/{total} anchoMin={anchoMin:F2} excedidas={aulasExcedidas}\n" + sb);
        EditorApplication.Exit(ok ? 0 : 1);
    }
}
