namespace Framework.Abstraction
{
    /// <summary>
    /// 统一操作结果。驱动层把厂商错误码翻译成本类型后再返回上层。
    /// </summary>
    public class OperationResult
    {
        /// <summary>操作是否成功</summary>
        public bool IsOk { get; private set; }

        /// <summary>结果说明或错误信息</summary>
        public string Message { get; private set; }

        private OperationResult(bool isOk, string message)
        {
            IsOk = isOk;
            Message = message;
        }

        /// <summary>构造成功结果</summary>
        public static OperationResult Ok()
        {
            return new OperationResult(true, string.Empty);
        }

        /// <summary>构造失败结果</summary>
        public static OperationResult Fail(string message)
        {
            return new OperationResult(false, message);
        }
    }
}
