using System;

namespace CapyCursor
{
    internal static class AppStorage
    {
        // 自检和预览共用正式版的读写逻辑，但不读写当前用户的资料。
        public static string LocalRoot
        {
            get
            {
#if INCLUDE_VERIFY
                return VerificationSession.Root;
#else
                return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
#endif
            }
        }
    }
}
