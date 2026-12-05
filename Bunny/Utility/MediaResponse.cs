using BunnySrv.Extensions;
using BunnySrv.Models;
using Microsoft.AspNetCore.Mvc;

namespace BunnySrv.Utility {
    public static class MediaResponse {
        public enum Integrity { Ok, SizeMismatch, Incomplete, Missing }

        /// <summary>
        /// Checks a stored file without reading it: only the last block is decrypted.
        /// </summary>
        public static Integrity Check(BunnyFile file) {
            if(!File.Exists(file.StoragePath)) {
                return Integrity.Missing;
            }

            using MediaReadStream stream = file.OpenRead();
            return GetIntegrity(stream, file);
        }

        private static Integrity GetIntegrity(MediaReadStream stream, BunnyFile file) {
            // Less data than recorded means the upload was cut off; the file cannot be served whole
            if(stream.IsCorrupt || stream.Length < file.FileSize) {
                return Integrity.Incomplete;
            }

            return stream.Length == file.FileSize ? Integrity.Ok : Integrity.SizeMismatch;
        }

        /// <summary>
        /// Serves a stored file with HTTP Range support. Every check happens before the response starts,
        /// so a broken file gets a clean error instead of a cut-off body.
        /// </summary>
        /// <param name="downloadName">Name for Content-Disposition: attachment, or null to serve inline.</param>
        /// <param name="headerFileName">Value for the File-Name header, or null to send no File-Name/File-Size headers.</param>
        public static IActionResult Serve(HttpResponse response, BunnyFile file, string contentType, string? downloadName, string? headerFileName, ILogger logger) {
            if(!File.Exists(file.StoragePath)) {
                return new BadRequestObjectResult(new { Reason = "File not found" });
            }

            MediaReadStream stream = file.OpenRead();
            switch(GetIntegrity(stream, file)) {
                case Integrity.Incomplete:
                    stream.Dispose();
                    logger.LogError("Stored file '{fileName}' is incomplete ({storedSize} of {fileSize} bytes), refusing to serve it", file.FileName, stream.Length, file.FileSize);
                    return new ObjectResult(new { Reason = "Stored file is incomplete, the upload was interrupted. Please upload it again." }) { StatusCode = StatusCodes.Status500InternalServerError };
                case Integrity.SizeMismatch:
                    logger.LogWarning("Stored file '{fileName}' has {storedSize} bytes, but {fileSize} were recorded", file.FileName, stream.Length, file.FileSize);
                    break;
            }

            if(headerFileName != null) {
                response.AddFileHeaders(headerFileName, stream.Length);
            }

            return new FileStreamResult(stream, contentType) {
                FileDownloadName = downloadName ?? string.Empty,
                EnableRangeProcessing = true
            };
        }
    }
}
