using Microsoft.AspNetCore.Mvc;
using System.Drawing;

namespace Demo.Controllers
{
    [Route("api/[controller]/[action]")]
    public class UeditorController : Controller
    {
        private readonly IWebHostEnvironment _env;
        public UeditorController(IWebHostEnvironment env)
        {
            _env = env;
        }

        [HttpGet, HttpPost]
        public IActionResult Process()
        {
            string action = Request.Query["action"];

            // 1️⃣ 编辑器初始化时返回配置
            if (action == "config")
            {
                var config = new
                {
                    imageActionName = "uploadimage",
                    imageUrlPrefix="", //URL前缀
                    imageFieldName = "upfile",
                    imageAllowFiles = new[] { ".png", ".jpg", ".jpeg", ".gif", ".bmp" },
                    imageMaxSize = 5 * 1024 * 1024, // 5MB

                    imageManagerActionName= "listimage",
                    imageManagerUrlPrefix="",
                    imageManagerListPath = "/upload/image/",
                    imageManagerListSize=20,

                    videoActionName = "uploadvideo",
                    VideoUrlPrefix="", // URL前缀
                    videoFieldName = "upfile",
                    videoAllowFiles = new[] { ".mp4", ".avi", ".wmv", ".mov" },
                    videoMaxSize = 50 * 1024 * 1024, // 50MB

                    fileActionName = "uploadfile",
                    fileFieldName = "upfile",
                    fileAllowFiles = new[] { ".zip", ".rar", ".pdf", ".txt", ".docx" },
                    fileMaxSize = 10 * 1024 * 1024, // 10MB
                };

                return Json(config);
            }

            if (action == "listimage")
            {
                int start = int.Parse(Request.Query["start"]);
                var dir= Path.Combine(_env.WebRootPath ?? "wwwroot", "upload", "images");
                var files = Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories)
                .Where(f => new[] { ".jpg", ".png", ".jpeg", ".gif" }.Contains(Path.GetExtension(f).ToLower()))
                .OrderByDescending(f => System.IO.File.GetLastWriteTime(f))
                .Skip(start)
                .Take(20)
                .Select(f => new { url = "/upload/images/" + Path.GetRelativePath(dir, f).Replace("\\", "/") })
                .ToList();
                return Json(new
                {
                    state = "SUCCESS",
                    list = files,
                    start,
                    total = files.Count
                });
            }

            // 2️⃣ 上传文件处理
            var file = Request.Form.Files.FirstOrDefault();
            if (file == null)
                return Json(new { state = "未选择文件" });

            string actionType = action ?? "uploadfile";
            string ext = Path.GetExtension(file.FileName).ToLower();

            // 文件类型分类
            string folder;
            string[] allowedExtensions;
            long maxSize;
            switch (actionType)
            {
                case "uploadimage":
                    folder = "images";
                    allowedExtensions = new[] { ".png", ".jpg", ".jpeg", ".gif", ".bmp" };
                    maxSize = 5 * 1024 * 1024;
                    break;

                case "uploadvideo":
                    folder = "videos";
                    allowedExtensions = new[] { ".mp4", ".avi", ".wmv", ".mov" };
                    maxSize = 50 * 1024 * 1024;
                    break;

                default:
                    folder = "files";
                    allowedExtensions = new[] { ".zip", ".rar", ".pdf", ".txt", ".docx","doc","xlsx","xls" };
                    maxSize = 10 * 1024 * 1024;
                    break;
            }

            // 3️⃣ 检查扩展名
            if (!allowedExtensions.Contains(ext))
            {
                return Json(new
                {
                    state = $"不允许上传该类型文件（{ext}）",
                    original = file.FileName
                });
            }

            // 4️⃣ 检查文件大小
            if (file.Length > maxSize)
            {
                return Json(new
                {
                    state = $"文件大小超过限制：{maxSize / 1024 / 1024}MB",
                    original = file.FileName
                });
            }

            // 5️⃣ 自动按日期创建子目录
            string datePath = Path.Combine(DateTime.Now.Year.ToString(),
                                           DateTime.Now.Month.ToString("00"),
                                           DateTime.Now.Day.ToString("00"));
            string uploadRoot = Path.Combine(_env.WebRootPath ?? "wwwroot", "upload", folder, datePath);
            Directory.CreateDirectory(uploadRoot);

            // 6️⃣ 生成唯一文件名（保留原始文件名安全化）
            string safeFileName = Path.GetFileNameWithoutExtension(file.FileName);
            safeFileName = string.Join("_", safeFileName.Split(Path.GetInvalidFileNameChars()));
            string finalFileName = $"{DateTime.Now:yyyyMMddHHmmssfff}_{Guid.NewGuid():N}{ext}";

            string savePath = Path.Combine(uploadRoot, finalFileName);
            using (var stream = System.IO.File.Create(savePath))
                file.CopyTo(stream);

            string url = $"/upload/{folder}/{datePath.Replace("\\", "/")}/{finalFileName}";

            return Json(new
            {
                state = "SUCCESS",
                url,
                title = safeFileName,
                original = file.FileName,
                type = ext,
                size = file.Length
            });
        }

    }
}
