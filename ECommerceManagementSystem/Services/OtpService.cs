
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using ECommerceManagementSystem.Models;

namespace ECommerceManagementSystem.Services
{
    public class OtpService
    {
        private readonly PasswordHasher<PendingRegistration> _hasher = new();

        // Generate secure 6-digit OTP
        public string GenerateOtp()
        {
            return RandomNumberGenerator
                .GetInt32(100000, 1000000)
                .ToString();
        }

        // Hash OTP before saving in database
        public string HashOtp(string otp)
        {
            return _hasher.HashPassword(
                new PendingRegistration(),
                otp
            );
        }

        // Verify entered OTP
        public bool VerifyOtp(string hashedOtp, string enteredOtp)
        {
            var result = _hasher.VerifyHashedPassword(
                new PendingRegistration(),
                hashedOtp,
                enteredOtp
            );

            return result != PasswordVerificationResult.Failed;
        }
    }
}
