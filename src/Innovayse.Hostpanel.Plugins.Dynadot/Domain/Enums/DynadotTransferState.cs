namespace Innovayse.Hostpanel.Plugins.Dynadot.Domain.Enums;

/// <summary>What the status word of a transfer order means for an order that is waiting to finish.</summary>
internal enum DynadotTransferState
{
    /// <summary>The transfer is complete.</summary>
    Transferred = 1,

    /// <summary>The transfer is still being worked on.</summary>
    Pending = 2,

    /// <summary>The transfer failed or was cancelled, so waiting longer will not help.</summary>
    Failed = 3,
}
