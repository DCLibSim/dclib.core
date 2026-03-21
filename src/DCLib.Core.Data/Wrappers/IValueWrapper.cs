namespace DCLib.Core.Data.Wrappers;

/// <summary>
/// A combined IComparable and IEquatable wrapper to make sure all
/// value-objects are comparable and equatable.
/// </summary>
public interface IValueWrapper<T> : IComparable<T>, IEquatable<T>
{
}