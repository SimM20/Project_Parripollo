using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Configuración del Modo Historia (Ruta 40): ruta propia escalable, recursos iniciales y condición de victoria.
/// </summary>
[CreateAssetMenu(fileName = "StoryModeConfig", menuName = "Asado/Modos/Config Modo Historia")]
public class StoryModeConfigSO : ScriptableObject
{
    [Header("Ruta de paradas")]
    [Tooltip("Ruta propia del Modo Historia. Escala sumando LocationSO sin tocar RutaModoRapido.")]
    public LocationRouteSO route;

    [Header("Arranque Día 1")]
    [Min(0f)]
    public float startingMoney = 1000f;

    [Tooltip("Stock inicial del Día 1. Si está vacío, CoolerSystem usa el initialStock serializado en escena.")]
    public List<InventoryStockEntry> initialStock = new List<InventoryStockEntry>();

    [Header("Victoria")]
    [Tooltip("Jornadas completadas con los cortes de la última parada ya desbloqueados para ganar la historia. " +
             "1 = dos noches después de comprar la última parada (1ª noche habilita sus cortes, 2ª noche los juega).")]
    [Min(1)]
    public int requiredNightsWithFinalMenu = 1;

    [Header("Visual")]
    [Tooltip("Ícono o sello representativo del Modo Historia en el selector (placeholder del proyecto).")]
    public Sprite modeIcon;
}
