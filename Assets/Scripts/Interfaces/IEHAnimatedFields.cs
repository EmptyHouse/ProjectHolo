/// <summary>
/// A component whose fields are animated by clips. Baked animation (EHBakedAnimationPlayer) sets them through this
/// instead of reflection. FieldHash is Animator.StringToHash of the field name as the clip names it, for example
/// "AnimHorizontalSpeed" or "ColliderSize.Y". Bools and enums are passed as floats, as the Animator stores them.
/// </summary>
public interface IEHAnimatedFields
{
    /// <returns>false if this component has no animated field with that hash</returns>
    public bool SetAnimatedField(int FieldHash, float Value);

    /// <returns>false if this component has no animated field with that hash</returns>
    public bool TryGetAnimatedField(int FieldHash, out float Value);
}
