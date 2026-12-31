using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace MiSoNyeo.Editor
{
    /// <summary>WebGL 빌드가 끝나면 결과물을 HTML 파일 하나로 묶어 빌드 폴더 옆에 만든다. 서버 없이 더블클릭으로 실행할 수 있다.</summary>
    public class SingleHtmlBuild : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        // 7의 배수여야 조각마다 따로 디코딩할 수 있다.
        const int ChunkSize = 7 << 19;

        // Build 폴더의 파일을 blob 주소로 바꾼다. 다 쓴 글자는 바로 지워 메모리를 돌려준다.
        const string Loader = @"
      function embedded(name) {
        var parts = [];
        document.querySelectorAll('script[data-file=""' + name + '""]').forEach(function (tag) {
          var text = tag.textContent, bytes = new Uint8Array(Math.floor(text.length * 7 / 8));
          for (var i = 0, n = 0, value = 0, bits = 0; i < text.length; i++) {
            value = (value & 127) << 7 | text.charCodeAt(i) & 127;
            bits += 7;
            if (bits >= 8) bytes[n++] = value >> (bits -= 8);
          }
          parts.push(bytes);
          tag.remove();
        });
        return URL.createObjectURL(new Blob(parts, { type: name.endsWith('.js') ? 'text/javascript' : 'application/octet-stream' }));
      }
";

        // 유니티 기본 화면은 1280x720으로 고정되어 작은 창에서 잘린다. 16:9를 지키면서 창에 맞춘다.
        const string FitToWindow = @"
#unity-container { --footer: 38px }
#unity-container.unity-mobile { --footer: 0px; background: #231F20 }
#unity-fullscreen-container:not(:fullscreen) {
  width: min(100vw, (100dvh - var(--footer)) * 16 / 9) !important;
  height: min(100vw * 9 / 16, 100dvh - var(--footer)) !important;
}
.unity-mobile #unity-fullscreen-container:not(:fullscreen) { position: absolute; inset: 0; margin: auto }
";

        public int callbackOrder => 0;

        // 이 설정은 프로젝트가 아니라 각자의 Library에 저장되므로 빌드할 때마다 지정한다.
        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform == BuildTarget.WebGL)
                EditorUserBuildSettings.SetPlatformSettings("WebGL", "CodeOptimization", "DiskSizeLTO");
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform == BuildTarget.WebGL)
                Bundle(report.summary.outputPath, Path.Combine(Path.GetDirectoryName(Path.GetFullPath(report.summary.outputPath)), PlayerSettings.productName + ".html"));
        }

        static void Bundle(string folder, string output)
        {
            var html = File.ReadAllText(Path.Combine(folder, "index.html"));
            var template = Path.Combine(folder, "TemplateData");

            var css = Regex.Replace(File.ReadAllText(Path.Combine(template, "style.css")), @"url\(\s*['""]?([^'"")]+)['""]?\)",
                m => $"url('{DataUri(Path.Combine(template, m.Groups[1].Value))}')", RegexOptions.IgnoreCase);
            html = Replace(html, @"<link rel=""stylesheet"" href=""TemplateData/style.css"">", _ => $"<style>\n{css}{FitToWindow}</style>");
            html = Replace(html, @"TemplateData/([\w.-]+)", m => DataUri(Path.Combine(template, m.Groups[1].Value)));
            html = Replace(html, @"buildUrl\s*\+\s*[""']/([^""']+)[""']", m => File.Exists(Path.Combine(folder, "Build", m.Groups[1].Value))
                ? $"embedded(\"{m.Groups[1].Value}\")"
                : throw new BuildFailedException($"Build 폴더에 없는 파일입니다: {m.Groups[1].Value}"));
            // 일부만 바뀌어도 실행되지 않으므로, 선언 말고 외부 파일을 가리키는 곳이 남았는지 확인한다.
            if (Regex.IsMatch(css, @"url\((?!'data:)", RegexOptions.IgnoreCase) || html.Contains("TemplateData/") || Regex.Matches(html, @"\bbuildUrl\b").Count != 1)
                throw new BuildFailedException("index.html에 HTML 파일로 묶지 못한 외부 파일 경로가 남았습니다.");
            // blob 주소는 실행할 때마다 달라서, 캐시를 켜 두면 브라우저 저장 공간에 게임 데이터가 계속 쌓인다.
            html = Replace(html, @"var config = \{", m => m.Value + "\n        cacheControl: function () { return \"no-store\"; },");

            // 데이터 태그가 먼저 읽혀야 하므로 실행 스크립트 앞에 넣는다.
            var start = html.IndexOf("<script>", StringComparison.Ordinal);
            if (start < 0) throw new BuildFailedException("index.html에서 실행 스크립트를 찾지 못했습니다.");
            using var writer = new StreamWriter(output, false, new UTF8Encoding(false));
            writer.Write(html.Substring(0, start));
            foreach (var file in Directory.GetFiles(Path.Combine(folder, "Build")).OrderBy(f => f, StringComparer.Ordinal))
            {
                var bytes = File.ReadAllBytes(file);
                for (var i = 0; i < bytes.Length; i += ChunkSize)
                    writer.Write($"<script type=\"text/plain\" data-file=\"{Path.GetFileName(file)}\">{Encode(bytes, i, Math.Min(ChunkSize, bytes.Length - i))}</script>\n");
            }
            writer.Write("<script>" + Loader);
            writer.Write(html.Substring(start + "<script>".Length));
        }

        /// <summary>7비트씩 글자 하나로 바꾼다. Base64는 용량이 33% 늘지만 이 방식은 17%만 는다. 디코딩은 글자 코드의 아래 7비트만 읽는다.</summary>
        static StringBuilder Encode(byte[] bytes, int start, int count)
        {
            var text = new StringBuilder(count * 8 / 7 + 1);
            int value = 0, bits = 0;
            void Append(int code) =>
                // HTML이 다른 글자로 바꾸거나 태그로 읽는 글자는 8번째 비트를 켜서 피한다.
                text.Append((char)(code == 0 || code == '\r' || code == '<' ? code | 128 : code));

            for (var i = start; i < start + count; i++)
            {
                value = (value << 8 | bytes[i]) & 0x7FFF;
                for (bits += 8; bits >= 7;) Append(value >> (bits -= 7) & 127);
            }
            if (bits > 0) Append(value << (7 - bits) & 127);
            return text;
        }

        static string Replace(string html, string pattern, MatchEvaluator evaluator)
        {
            // 유니티가 템플릿을 바꾸면 실행되지 않는 파일이 조용히 만들어지므로 빌드를 실패시킨다.
            if (!Regex.IsMatch(html, pattern)) throw new BuildFailedException($"index.html에서 다음 부분을 찾지 못했습니다: {pattern}");
            return Regex.Replace(html, pattern, evaluator);
        }

        static string DataUri(string file) =>
            $"data:image/{(file.EndsWith(".ico") ? "x-icon" : "png")};base64,{Convert.ToBase64String(File.ReadAllBytes(file))}";
    }
}
