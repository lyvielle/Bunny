using Bunny.Shared.Extensions;
using Bunny.Shared.Requests;
using BunnySrv.Models;
using System.Diagnostics;
using System.Security.Cryptography;

namespace BunnySrv.Factories
{
    public static class BunnyAccessDescriptorFactory {
        public static bool TryCreate(PublishInfoContent publishInfo, out BunnyAccessDescriptor accessDescriptor, string? inheritId = null, string? inheritHash = null) {
            try {
                string? accessId = inheritId;
                if(string.IsNullOrEmpty(accessId)) {
                    byte[] buffer = SHA256.HashData(Guid.NewGuid().ToByteArray())[..16];
                    accessId = buffer.ByteArrayToString();

                    BunnyConfig config = BunnyConfig.Load();
                    while(config.GetAccessDescriptorByAccessId(accessId) != null) {
                        buffer = SHA256.HashData(Guid.NewGuid().ToByteArray())[..16];
                        accessId = buffer.ByteArrayToString();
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
                            return false;
                        }
                    } else {
                        return accessDescriptor.TrySetPasswordHash(publishInfo.PasswordHash);
                    }
                }

                return true;
            } catch(Exception ex) {
                Debug.WriteLine(ex);
                accessDescriptor = null!;
                return false;
            }
        }
    }
}