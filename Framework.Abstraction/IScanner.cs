namespace Framework.Abstraction
{
    /// <summary>扫码枪。读回扫码内容。依据 v2.0 正式版第 7 节接口契约表。</summary>
    public interface IScanner
    {
        /// <summary>读取条码内容</summary>
        OperationResult Read(out string code);
    }
}
