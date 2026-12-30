using Framework.Abstraction;

namespace Framework.Core
{
    /// <summary>
    /// IAuthService 最小实现：内存态三级角色。
    /// 依据 v2.0 正式版第 10 节「权限与审计」、B12（三级权限、按钮可用性按角色）。
    /// ponytail: B12 未定义认证方式，不做密码 / 账号表；登录留痕复用 ILogService.Operation，
    /// 不重复实现计时与记人。UserRole 枚举顺序即权限由低到高。
    /// </summary>
    public class AuthService : IAuthService
    {
        private readonly object syncRoot = new object();
        private readonly ILogService log;
        private string currentUser = string.Empty;
        private UserRole currentRole = UserRole.Operator;

        public AuthService(ILogService log)
        {
            this.log = log;
        }

        public string CurrentUser
        {
            get
            {
                lock (syncRoot)
                {
                    return currentUser;
                }
            }
        }

        public UserRole CurrentRole
        {
            get
            {
                lock (syncRoot)
                {
                    return currentRole;
                }
            }
        }

        public void Login(string user, UserRole role)
        {
            string name;
            lock (syncRoot)
            {
                currentUser = user ?? string.Empty;
                currentRole = role;
                name = currentUser;
            }
            if (log != null)
            {
                log.Operation(name, "Login " + role);
            }
        }

        public bool HasPermission(UserRole required)
        {
            lock (syncRoot)
            {
                return currentRole >= required;
            }
        }

        public void Logout()
        {
            string name;
            lock (syncRoot)
            {
                name = currentUser;
                currentUser = string.Empty;
                currentRole = UserRole.Operator;
            }
            if (log != null)
            {
                log.Operation(name, "Logout");
            }
        }
    }
}
