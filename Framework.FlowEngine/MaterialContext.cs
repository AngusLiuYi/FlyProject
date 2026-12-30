using System;
using System.Collections.Generic;

namespace Framework.FlowEngine
{
    /// <summary>
    /// 物料状态。依据 v2.0 正式版 5.5 节字段表「状态：在制 / 已完成 / 异常 / 待判定」。
    /// CC4：枚举与 MaterialContext 同文件，沿用既有风格。
    /// </summary>
    public enum MaterialStatus
    {
        /// <summary>在制</summary>
        InProcess,
        /// <summary>已完成</summary>
        Completed,
        /// <summary>异常</summary>
        Fault,
        /// <summary>待判定</summary>
        Pending
    }

    /// <summary>
    /// 物料上下文：一片一份，随流转；流程之间只认交接区，不走成员变量直传。
    /// 依据 v2.0 正式版 5.5 节字段表、图 12 与 5.2 表 MaterialContext 行。
    /// 判定结果 / 过程数据「每工位追加，不覆盖」，故用列表追加而非字典覆盖（ponytail:）。
    /// 时间戳 / 交接留痕由 AddHandover 记 DateTime.UtcNow、来源、去向与当时的状态。
    /// </summary>
    public class MaterialContext
    {
        private readonly List<string> results = new List<string>();
        private readonly List<string> handovers = new List<string>();

        /// <summary>唯一标识，从入料到出料全程绑定</summary>
        public string Sn { get; set; }

        /// <summary>来源工位，Manager 据此路由</summary>
        public string FromStation { get; set; }

        /// <summary>去向工位，Manager 据此路由</summary>
        public string ToStation { get; set; }

        /// <summary>物料走到哪个流程的哪一步，异常时用于定位</summary>
        public int CurrentStep { get; set; }

        /// <summary>在制 / 已完成 / 异常 / 待判定</summary>
        public MaterialStatus Status { get; set; }

        /// <summary>
        /// 追加一条判定结果或过程数据，不覆盖已有条目（5.5 表）。
        /// MES 要的字段从这里取；字段名与格式未定，本轮用字符串承载。
        /// </summary>
        public void AddResult(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            results.Add(text);
        }

        /// <summary>判定结果 / 过程数据快照</summary>
        public string[] GetResults()
        {
            return results.ToArray();
        }

        /// <summary>记一次交接：时间、来源、去向、双方状态</summary>
        public void AddHandover(string from, string to)
        {
            handovers.Add(DateTime.UtcNow.ToString("o") + " | " + (from ?? string.Empty)
                + " -> " + (to ?? string.Empty) + " | " + Status);
        }

        /// <summary>交接留痕快照</summary>
        public string[] GetHandovers()
        {
            return handovers.ToArray();
        }

        /// <summary>清空上下文，复位流程调用</summary>
        public void Clear()
        {
            Sn = string.Empty;
            FromStation = string.Empty;
            ToStation = string.Empty;
            CurrentStep = 0;
            Status = MaterialStatus.InProcess;
            results.Clear();
            handovers.Clear();
        }
    }
}
