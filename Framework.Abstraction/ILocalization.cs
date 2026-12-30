using System;

namespace Framework.Abstraction
{
    /// <summary>
    /// 多语言契约。依据 v2.0 正式版第 4.7 节成员表、图 8、B31、B38。
    /// AA2：接口放抽象层，实现与框架内置词条归 Framework.Localization；本阶段不写实现。
    /// BB7：Fly 确认不需要热重载、重启后切换可接受，B31 修订为「启动时选定、重启生效」；
    /// 本接口签名一个成员都不改，LanguageChanged 事件能力保留但框架不主动广播（供二期运行时切换）。
    /// 契约行为（4.7 表）：缺词条回退默认语言并记日志，不把 Key 显示给操作员；语言与格式分离、不做单位换算。
    /// ponytail: 项目外挂语言包格式仍标 B31，不能确定，本接口不臆造格式与目录解析。
    /// 成员参数类型（double / DateTime / string[] / bool 返回值）按 4.8 BCL 常规取，文档未给签名，属工程推断。
    /// </summary>
    public interface ILocalization
    {
        /// <summary>按当前语言取词条；缺词条回退默认语言并记日志</summary>
        string Get(string key);

        /// <summary>按指定语言取词条（4.7 表 Get(key, culture)）</summary>
        string Get(string key, string culture);

        /// <summary>当前语言</summary>
        string CurrentCulture { get; }

        /// <summary>校验语言包并切换；返回是否切换成功，不通过保持原语言（4.7 步 2 / 3）</summary>
        bool SetCulture(string culture);

        /// <summary>已挂载语言列表（框架内置 + 项目外挂合并结果），供 P09 下拉使用</summary>
        string[] AvailableCultures { get; }

        /// <summary>数值格式随 Culture；数值本身不变、不做单位换算</summary>
        string FormatNumber(double value);

        /// <summary>日期格式随 Culture</summary>
        string FormatDate(DateTime value);

        /// <summary>切换成功后广播，参数为新语言（4.7 表 LanguageChanged 事件）；BB7 定本版不主动广播</summary>
        event Action<string> LanguageChanged;
    }
}
