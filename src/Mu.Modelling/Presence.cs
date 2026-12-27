namespace Mu.Modelling
{
    /// <summary>
    /// Records whether a capability applies to a type and whether the type provides it.
    /// </summary>
    public enum Presence
    {
        /// <summary>
        /// The capability does not apply to the type.
        /// </summary>
        NotApplicable = 0,

        /// <summary>
        /// The capability applies but is missing.
        /// </summary>
        Missing = 1,

        /// <summary>
        /// The type provides the capability.
        /// </summary>
        Present = 2,
    }
}