using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Contador global de misiones: 3 rescates + cerrar la puerta de salida.
// Tambien cuenta las personas salvadas que llegan al patio.
public class GestorMisiones : MonoBehaviour
{
    public static GestorMisiones Instancia { get; private set; }

    [SerializeField] int totalRescatables = 3;
    [SerializeField] HumoAmbiente humoAmbiente;
    [SerializeField] TMP_Text textoObjetivos;

    public int Rescatadas { get; private set; }
    public int PersonasSalvadas { get; private set; }
    public bool PuertaSalidaCerrada { get; private set; }
    public bool DesorientadaGuiada { get; private set; }
    public int MisionesCumplidas => Rescatadas + (PuertaSalidaCerrada ? 1 : 0);
    public int TotalMisiones => totalRescatables + 1;

    readonly HashSet<PersonaEvacuando> yaContadas = new HashSet<PersonaEvacuando>();

    void Awake()
    {
        Instancia = this;
        if (humoAmbiente == null)
            humoAmbiente = FindObjectOfType<HumoAmbiente>();
        ActualizarObjetivos();
    }

    void OnEnable() => PersonaEvacuando.AlLlegarAlPatio += AlLlegarAlPatio;
    void OnDisable() => PersonaEvacuando.AlLlegarAlPatio -= AlLlegarAlPatio;

    void AlLlegarAlPatio(PersonaEvacuando persona)
    {
        if (persona == null || !yaContadas.Add(persona))
            return;

        PersonasSalvadas++;
        if (persona.Tipo == TipoPersona.Rescatable)
            Rescatadas++;
        ActualizarObjetivos();
    }

    public void RegistrarPuertaCerrada()
    {
        if (PuertaSalidaCerrada)
            return;

        PuertaSalidaCerrada = true;
        if (humoAmbiente != null)
            humoAmbiente.FrenarHumo();
        ActualizarObjetivos();
    }

    public void RegistrarDesorientadaGuiada()
    {
        DesorientadaGuiada = true;
        ActualizarObjetivos();
    }

    void ActualizarObjetivos()
    {
        if (textoObjetivos == null)
            return;

        textoObjetivos.text =
            $"Rescata personas heridas: {Rescatadas}/{totalRescatables}\n" +
            $"Cierra la puerta del aula incendiada: {(PuertaSalidaCerrada ? "Si" : "No")}\n" +
            $"Personas a salvo en el patio: {PersonasSalvadas}";
    }
}
