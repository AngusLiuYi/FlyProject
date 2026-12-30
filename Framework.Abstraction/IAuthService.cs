namespace Framework.Abstraction
{
    /// <summary>三级权限（B12）；枚举顺序即权限由低到高</summary>
    public enum UserRole
    {
        Operator,
        Engineer,
        Admin
    }

    /// <summary>
    /// 权限与审计：按钮可用性按角色（第 10 节）。
    /// ponytail: B12 未定义认证方式，本接口只管角色，不臆造密码 / 账号表；
    /// 「记人记时」由 ILogService.Operation 承担，不重复实现。
    /// </summary>
    public interface IAuthService
    {
        /// <summary>当前用户</summary>
        string CurrentUser { get; }

        /// <summary>当前角色</summary>
        UserRole CurrentRole { get; }

        /// <summary>切换用户并指定角色</summary>
        void Login(string user, UserRole role);

        /// <summary>是否达到所需角色</summary>
        bool HasPermission(UserRole required);

        /// <summary>退出登录，回到最低权限</summary>
        void Logout();
    }
}
