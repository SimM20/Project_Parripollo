using System.Collections.Generic;

/// <summary>
/// Lo que se muestra de un objeto con el puntero encima: el nombre (va en el cartelito junto al
/// puntero y en la barra de abajo), su estado y las acciones que se pueden hacer con él, cada una con
/// el ícono de su control. Lo llena <see cref="HoverInfoResolver"/> y lo dibuja <see cref="HoverInfoLayer"/>.
/// </summary>
public class HoverInfo
{
    /// <summary>Hasta cuántas acciones entran en la barra.</summary>
    public const int MaxActions = 4;

    public readonly struct Action
    {
        public readonly HintPrompt Prompt;
        public readonly string Text;
        /// <summary>Versión corta, para cuando la barra no da abasto. Vacía = siempre <see cref="Text"/>.</summary>
        public readonly string ShortText;

        public Action(HintPrompt prompt, string text, string shortText = null)
        {
            Prompt = prompt;
            Text = text;
            ShortText = shortText;
        }

        public string Label(bool compact) => compact && !string.IsNullOrEmpty(ShortText) ? ShortText : Text;
    }

    /// <summary>
    /// Dato que va después del estado, separado por " · ". Si la barra no da abasto, los menores (lo que
    /// ya se ve en otro lado, como la paciencia) se sacan; el resto se queda y se achica la letra.
    /// </summary>
    public readonly struct Detail
    {
        public readonly string Text;
        public readonly bool Minor;

        public Detail(string text, bool minor)
        {
            Text = text;
            Minor = minor;
        }
    }

    /// <summary>Nombre del objeto ("Carbón", "Vacío", "Cliente").</summary>
    public string Title;

    /// <summary>Estado en una línea ("Encendido · le quedan 40 s"). Puede ir vacío. No se recorta nunca.</summary>
    public string Status;

    /// <summary>Datos que siguen al estado y se pueden sacar si no entran (ver <see cref="Detail"/>).</summary>
    public readonly List<Detail> Details = new List<Detail>(4);

    /// <summary>El estado es un aviso (se quema, ceniza, se va el cliente): va en otro color.</summary>
    public bool Warning;

    /// <summary>Se ve solo en la barra, sin el cartelito junto al puntero (mientras se arrastra algo).</summary>
    public bool HideCursorLabel;

    public readonly List<Action> Actions = new List<Action>(MaxActions);

    public bool IsEmpty => string.IsNullOrEmpty(Title);

    public void Clear()
    {
        Title = null;
        Status = null;
        Warning = false;
        HideCursorLabel = false;
        Details.Clear();
        Actions.Clear();
    }

    public void AddDetail(string text, bool minor = false)
    {
        if (!string.IsNullOrEmpty(text))
            Details.Add(new Detail(text, minor));
    }

    public void Add(HintInput input, string textKey, string shortKey = null) => Add(new HintPrompt(input), textKey, shortKey);

    public void Add(GameAction action, string textKey, string shortKey = null) => Add(HintPrompt.For(action), textKey, shortKey);

    public void Add(HintPrompt prompt, string textKey, string shortKey = null)
    {
        if (Actions.Count < MaxActions)
            Actions.Add(new Action(prompt, Loc.Get(textKey), shortKey != null ? Loc.Get(shortKey) : null));
    }

    /// <summary>Misma información (para no redibujar la barra cada frame si no cambió nada).</summary>
    public bool SameAs(HoverInfo other)
    {
        if (other == null || Title != other.Title || Status != other.Status || Warning != other.Warning
            || HideCursorLabel != other.HideCursorLabel || Actions.Count != other.Actions.Count
            || Details.Count != other.Details.Count)
            return false;

        for (int i = 0; i < Details.Count; i++)
        {
            if (Details[i].Text != other.Details[i].Text || Details[i].Minor != other.Details[i].Minor)
                return false;
        }

        for (int i = 0; i < Actions.Count; i++)
        {
            Action a = Actions[i];
            Action b = other.Actions[i];
            if (a.Text != b.Text || a.ShortText != b.ShortText || a.Prompt.input != b.Prompt.input || a.Prompt.action != b.Prompt.action)
                return false;
        }
        return true;
    }

    public void CopyFrom(HoverInfo other)
    {
        Title = other.Title;
        Status = other.Status;
        Warning = other.Warning;
        HideCursorLabel = other.HideCursorLabel;
        Details.Clear();
        Details.AddRange(other.Details);
        Actions.Clear();
        Actions.AddRange(other.Actions);
    }
}
