namespace LoopBlast.Simulation
{
    /// <summary>Why a level was lost, so the view can show the matching reason line.</summary>
    public enum LossReason
    {
        /// <summary>A Shooter or linked group finished its lap with Ammo and found too few free Slots (D8).</summary>
        SlotOverflow,

        /// <summary>No sequence of inputs can bring an exposed Color's Shooter onto the Conveyor (D15); presented as Locked (D23).</summary>
        Stall
    }
}
