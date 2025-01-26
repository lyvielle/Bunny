using Microsoft.Net.Http.Headers;

namespace BunnySrv.Models {
    public static class MultipartRequestHelper {
        public static bool IsMultipartContentType(string? contentType) {
            return !string.IsNullOrEmpty(contentType)
                   && contentType.Contains("multipart/", StringComparison.OrdinalIgnoreCase);
        }

        public static string GetBoundary(MediaTypeHeaderValue contentType, int lengthLimit = 70) {
            var boundary = HeaderUtilities.RemoveQuotes(contentType.Boundary).Value;
            if(string.IsNullOrWhiteSpace(boundary))
                throw new InvalidDataException("Missing content-type boundary.");

            if(boundary.Length > lengthLimit)
                throw new InvalidDataException($"Multipart boundary length limit {lengthLimit} exceeded.");

            return boundary;
        }
    }
}