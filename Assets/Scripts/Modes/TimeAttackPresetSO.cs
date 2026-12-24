using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Configuración de una dificultad del Modo Contrarreloj.
/// Define qué cortes entran en juego, la duración real de la jornada y la presión de llegada/paciencia.
/// </summary>
[CreateAssetMenu(fileName = "TimeAttackPreset", menuName = "Asado/Modos/Preset Contrarreloj")]
public class TimeAttackPresetSO : ScriptableObject
{
    [Header("Identidad")]
    public TimeAttackDifficulty difficulty = TimeAttackDifficulty.Easy;

    [Tooltip("Clave de localización del nombre corto (p. ej. timeattack.diff.easy).")]
    public string nameKey = "timeattack.diff.easy";

    [Tooltip("Clave de localización de la descripción corta para el selector de modo.")]
    public string descriptionKey = "timeattack.diff.easy.desc";

    [Tooltip("Ícono o sello representativo de esta dificultad (puede ser un corte del proyecto como placeholder).")]
    public Sprite icon;

    [Header("Menú habilitado")]
    [Tooltip("Cortes disponibles con stock infinito y habilitados en los pedidos durante esta dificultad.")]
    public List<MeatCutSO> enabledCuts = new List<MeatCutSO>();

    [Header("Ritmo de la jornada")]
    [Tooltip("Duración real en segundos desde apertura (06:30) hasta cierre (21:00).")]
    [Min(10f)]
    public float dayDurationSeconds = 240f;

    [Tooltip("Clientes esperados a lo largo de la jornada (define el intervalo promedio de llegada).")]
    [Min(1)]
    public int expectedCustomers = 14;

    [Tooltip("Cantidad máxima de clientes esperando en simultáneo.")]
    [Min(1)]
    public int maxSimultaneousCustomers = 3;

    [Tooltip("Tope de espera en segundos para la llegada del primer cliente.")]
    [Min(0.5f)]
    public float firstCustomerDelaySeconds = 4f;

    [Tooltip("Segundos base de paciencia de los clientes en esta dificultad.")]
    [Min(5f)]
    public float basePatienceSeconds = 95f;

    [Range(0f, 1f)]
    public float toppingOrderChance = 0.35f;

    [Range(0f, 1f)]
    public float sideOrderChance = 0.35f;

    [Tooltip("Tiempo máximo de combustión del carbón en segundos (0 = usa el valor base del asset).")]
    [Min(0f)]
    public float coalMaxBurnTime = 100f;

    [Header("Entorno opcional")]
    [Tooltip("Fondo DayCycleBackground opcional para esta dificultad en GameScene. Vacío = usa el fondo base de GameScene.")]
    public GameObject backgroundPrefab;

    [Tooltip("Fondo DayCycleBackground opcional para esta dificultad en EndScene (noche). Vacío = usa el fondo base de EndScene.")]
    public GameObject shopBackgroundPrefab;

    public bool IsCutEnabled(MeatCutSO cut)
    {
        if (cut == null || enabledCuts == null)
            return false;

        for (int i = 0; i < enabledCuts.Count; i++)
        {
            if (enabledCuts[i] == cut)
                return true;
        }

        return false;
    }
}
