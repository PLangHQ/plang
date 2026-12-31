using System.Reflection;
using IEncryption = global::app.module.key.code.IEncryption;

namespace PLang.Tests.App.Modules.encrypting;

public partial class EncryptionTests
{
    /// <summary>The app's own key provider with a count of the keys worked out from a password: every call goes on to it,
    /// and each <c>Derive</c> is counted. A proxy, so it counts that member whatever it takes and answers.</summary>
    public class Counting : DispatchProxy
    {
        private IEncryption _inner = null!;

        public int Worked { get; private set; }

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            if (method!.Name == "get_Name") return "counting";
            if (method.Name == "get_IsBuiltIn") return false;
            if (method.Name == "Derive") Worked++;
            try { return method.Invoke(_inner, args); }
            catch (TargetInvocationException ex) when (ex.InnerException != null) { throw ex.InnerException; }
        }

        internal static Counting Into(global::app.@this app)
        {
            var (inner, missing) = app.Code.Get<IEncryption>();
            if (inner == null) throw new System.InvalidOperationException(missing?.Message);
            var provider = Create<IEncryption, Counting>();
            var counting = (Counting)(object)provider;
            counting._inner = inner;
            if (!app.Code.Register(provider).Success || !app.Code.SetDefault<IEncryption>("counting").Success)
                throw new System.InvalidOperationException("the counting provider didn't take");
            return counting;
        }
    }
}
