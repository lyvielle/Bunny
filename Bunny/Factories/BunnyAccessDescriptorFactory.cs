using Bunny.Shared.Extensions;
using Bunny.Shared.Requests;
using BunnySrv.Models;
using System.Diagnostics;
using System.Security.Cryptography;

namespace BunnySrv.Factories
{
    public static class BunnyAccessDescriptorFactory {
        public static bool TryCreate(PublishInfoContent publishInfo, out BunnyAccessDescriptor accessDescriptor, out string failReason, string? inheritId = null, string? inheritHash = null) {
            failReason = string.Empty;
            try {
                string? accessId = inheritId;
                if(string.IsNullOrEmpty(accessId)) {
                    accessId = RandomNumberGenerator.GetBytes(16).ByteArrayToString();

                    BunnyConfig config = BunnyConfig.Load();
                    while(config.GetAccessDescriptorByAccessId(accessId) != null) {
                        accessId = RandomNumberGenerator.GetBytes(16).ByteArrayToString();
                    }
                }

                accessDescriptor = new() {
                    FileName = publishInfo.FileName,
                    AccessStartTime = DateTime.Now,
                    AccessEndTime = publishInfo.AccessEndTime,
                    AccessId = accessId,
                    ServeMediaMimeType = publishInfo.ServeMimeType,
                    ServeFileName = publishInfo.ServeFileName
                };

                if(publishInfo.IsPasswordProtected) {
                    if(string.IsNullOrEmpty(publishInfo.PasswordHash)) {
                        if(!string.IsNullOrEmpty(inheritHash)) {
                            accessDescriptor.IsPasswordProtected = true;
                            accessDescriptor.PasswordHash = inheritHash;
                        } else {
                            failReason = "A password is required to protect the file";
                            return false;
                        }
                    } else if(!accessDescriptor.TrySetPasswordHash(publishInfo.PasswordHash)) {
                        failReason = "Password hash is not a SHA-256 hash!";
                        return false;
                    }
                }

                return true;
            } catch(Exception ex) {
                Debug.WriteLine(ex);
                accessDescriptor = null!;
                failReason = "Unable to create the public link";
                return false;
            }
        }
    }
}