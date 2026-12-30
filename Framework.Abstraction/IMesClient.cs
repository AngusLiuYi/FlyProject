namespace Framework.Abstraction
{
    /// <summary>
    /// MES 对接。上传失败进队列，支持补传。
    /// 依据 v2.0 正式版第 7 节接口契约表与第 10 节 MES 对接行。
    /// </summary>
    public interface IMesClient
    {
        /// <summary>上传数据</summary>
        OperationResult Upload(string data);

        /// <summary>按关键字查询</summary>
        OperationResult Query(string key, out string result);

        /// <summary>补传失败队列中的数据</summary>
        OperationResult Reupload();

        /// <summary>待补传条数</summary>
        int PendingCount { get; }
    }
}
