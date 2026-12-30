namespace Framework.Abstraction
{
    /// <summary>RS-485 仪表，走 Modbus RTU。依据 v2.0 正式版第 7 节接口契约表。</summary>
    public interface IMeter
    {
        /// <summary>读取测量值</summary>
        OperationResult ReadValue(out double value);
    }
}
