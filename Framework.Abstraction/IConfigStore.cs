namespace Framework.Abstraction
{
    /// <summary>
    /// 配置与持久化：按名字读写一份配置文本。
    /// 依据 v2.0 正式版第 10 节「配置与持久化」与 B11 固化（配置用 JSON 文件）。
    /// ponytail: 只做文本存取，不解析 JSON、不引入第三方库；内容解释权归调用方，
    /// 需要结构化映射时再升级这一类。改配方 / 改点位的留痕由 ILogService.Operation 承担。
    /// </summary>
    public interface IConfigStore
    {
        /// <summary>读取配置文本；name 为不含扩展名的配置名，不存在时返回空字符串</summary>
        string Read(string name);

        /// <summary>写入配置文本</summary>
        void Write(string name, string text);
    }
}
