namespace DbzLegendsGame.Battle.Contracts;

/// <summary>
/// The shots of one fighter. The fight starts the action and spends its time here until the volley is finished; the volley
/// loads, spends the ki and sends the blasts.
/// </summary>
public interface IKiBlastVolley
{
    /// <summary>From 0 to 1.</summary>
    float Charge { get; }

    /// <summary>The number of blasts, known when the button is released.</summary>
    int Shots { get; }

    /// <summary>The last blast left: the fighter can act again.</summary>
    bool IsFinished { get; }

    void Start();

    /// <param name="isHeld">The button is held; the blasts leave when it is released.</param>
    void Update(bool isHeld, float seconds);

    /// <summary>The fighter was hit: what has not left is lost.</summary>
    void Cancel();
}
