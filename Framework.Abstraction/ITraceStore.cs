namespace Framework.Abstraction
{
    /// <summary>
    /// 数据追溯：每片产品的 SN、每步判定、原始值（第 10 节「按 SN 可查全过程」）。
    /// 依据 B11 固化：过程数据用 CSV 文件，数据库暂不启用。
    /// ponytail: MES 回执列本轮留空不写（Fly 第 4 条「MES 先不做」）；
    /// 按 SN 查询用全表扫描，不引入索引 / 数据库，量大再评估。
    /// </summary>
    public interface ITraceStore
    {
        /// <summary>追加一条过程记录</summary>
        void Append(string sn, string step, string value, string result);

        /// <summary>按 SN 查出全部过程记录（原始行）</summary>
        string[] Read(string sn);
    }
}
