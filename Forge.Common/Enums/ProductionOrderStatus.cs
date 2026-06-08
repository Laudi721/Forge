using System;
using System.Collections.Generic;
using System.Text;

namespace Forge.Common.Enums
{
    public enum ProductionOrderStatus : byte
    {
        New = 1, 
        InProgress, 
        Completed, 
        Cancelled, 
        OnHold
    }
}
