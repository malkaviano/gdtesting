namespace GdTesting.Simulation;

/// <summary>
/// Contract for domain entities and scene objects distinguished by a persistent UUID.
/// </summary>
public interface IIdentifiable
{
    Guid Id { get; }
}
