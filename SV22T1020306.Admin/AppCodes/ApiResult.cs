namespace SV22T1020306.Admin
{
    /// <summary>
    /// lop bieu dien kqua khi goi api
    /// </summary>
    public class ApiResult
    {
        public ApiResult(int code, string message)
        {
            Code = code;
            Message = message;
        }
        ///0: loi hoac ko thanh cong, lon hon 0: thanh cong va tra ve du lieu, nho hon 0: loi va tra ve thong bao loi
        public int Code { get; set; }
        public string Message { get; set; }
    }
}