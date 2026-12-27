namespace SkillSnap.Client.Services;

/// <summary>
/// Counts SkillSnap API calls made by the Blazor client during the current app session.
/// </summary>
public sealed class ApiRequestCounter
{
    private int _count;

    public int Count => _count;

    public event Action? Changed;

    public void Increment()
    {
        Interlocked.Increment(ref _count);
        Changed?.Invoke();
    }
}
