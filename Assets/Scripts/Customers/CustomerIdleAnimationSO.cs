using System;
using UnityEngine;

/// <summary>
/// Respiración (idle) de una imagen de cliente, tranquila y enojada: los cuadros de sus
/// spritesheets y cuánto dura cada uno. <see cref="CustomerSystem"/> la busca por <see cref="BaseSkin"/> y la reproduce
/// <see cref="CustomerView"/>.
/// </summary>
[CreateAssetMenu(fileName = "CustomerIdle", menuName = "Parripollo/Customer Idle Animation")]
public class CustomerIdleAnimationSO : ScriptableObject
{
    [Serializable]
    public struct Frame
    {
        public Sprite sprite;
        [Min(0.02f)] public float seconds;
    }

    [Tooltip("Imagen del pool de CustomerSystem a la que pertenece esta animación.")]
    [SerializeField] private Sprite baseSkin;

    [SerializeField] private Frame[] frames = Array.Empty<Frame>();

    [Tooltip("Versión agitada, para cuando se le está por acabar la paciencia. Vacío = sigue con la tranquila.")]
    [SerializeField] private Frame[] angryFrames = Array.Empty<Frame>();

    public Sprite BaseSkin => baseSkin;

    /// <summary>Cuadros a reproducir. Sin versión enojada devuelve la tranquila.</summary>
    public Frame[] GetFrames(bool angry) => angry && angryFrames.Length > 0 ? angryFrames : frames;
}
