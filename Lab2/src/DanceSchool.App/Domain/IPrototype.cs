namespace DanceSchool.App.Domain;

/// <summary>
/// Prototype: an object that can produce a copy of itself.
/// Typed and explicitly deep, unlike <see cref="ICloneable"/> which returns <c>object</c>
/// and does not say whether the copy is shallow or deep.
/// </summary>
public interface IPrototype<out T> where T : IPrototype<T>
{
    T Clone();
}
