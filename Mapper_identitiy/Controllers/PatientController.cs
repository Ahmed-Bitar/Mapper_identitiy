
using Mapper_identitiy.Model.Models;
using Mapper_identitiy.Model.ServisModel;
using Mapper_identitiy.Servis;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace Mapper_identitiy.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AccountController : ControllerBase
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly EmailVerificationService _emailService;
        private readonly ILogger<AccountController> _logger;
        private readonly IMemoryCache _memoryCache;

        private readonly TimeSpan CodeValidityDuration =
            TimeSpan.FromMinutes(1.5);

        public AccountController(
            UserManager<IdentityUser> userManager,
            EmailVerificationService emailService,
            ILogger<AccountController> logger,
            IMemoryCache memoryCache)
        {
            _userManager = userManager;
            _emailService = emailService;
            _logger = logger;
            _memoryCache = memoryCache;
        }

        [HttpPost("send-verification-code")]
        public async Task<IActionResult> SendVerificationCode(
            [FromBody] SendVerificationCodeRequest request)
        {
            if (string.IsNullOrEmpty(request.Email) ||
                !IsValidEmail(request.Email))
            {
                return BadRequest(new
                {
                    message = "Invalid email address."
                });
            }

            var existingUser = await _userManager.FindByEmailAsync(
                request.Email);

            if (existingUser != null)
            {
                _logger.LogWarning(
                    "Attempt to send verification code to existing email: {Email}",
                    request.Email);

                return Conflict(new
                {
                    message = "This email is already associated with an account."
                });
            }

            var verificationCode = GenerateVerificationCode();

            bool emailSent = await _emailService.SendVerificationEmail(
                request.Email,
                verificationCode);

            if (!emailSent)
            {
                _logger.LogError(
                    "Failed to send verification code to {Email}.",
                    request.Email);

                return StatusCode(500, new
                {
                    message = "Failed to send verification code."
                });
            }

            var verificationData = new VerificationData
            {
                Code = verificationCode,
                CodeGeneratedTime = DateTime.UtcNow
            };

            _memoryCache.Set(
                request.Email,
                verificationData,
                CodeValidityDuration
            );

            _logger.LogInformation(
                "Verification code sent to {Email}.",
                request.Email);

            return Ok(new
            {
                message = "Verification code sent successfully."
            });
        }

        [HttpPost("verify-code")]
        public IActionResult VerifyCode(
            [FromBody] VerifyCodeRequest request)
        {
            if (string.IsNullOrEmpty(request.Email) ||
                string.IsNullOrEmpty(request.Code))
            {
                return BadRequest(new
                {
                    message = "Email and verification code are required."
                });
            }

            if (!_memoryCache.TryGetValue(
                request.Email,
                out VerificationData savedData))
            {
                return BadRequest(new
                {
                    message = "Verification code has expired or is invalid."
                });
            }

            if (request.Code != savedData.Code)
            {
                return BadRequest(new
                {
                    message = "Invalid verification code."
                });
            }

            var timeElapsed =
                DateTime.UtcNow - savedData.CodeGeneratedTime;

            if (timeElapsed > CodeValidityDuration)
            {
                _memoryCache.Remove(request.Email);

                return BadRequest(new
                {
                    message = "Verification code has expired."
                });
            }

            _memoryCache.Remove(request.Email);

            return Ok(new
            {
                message = "Verification has been completed successfully."
            });
        }

        private bool IsValidEmail(string email)
        {
            try
            {
                var address = new System.Net.Mail.MailAddress(email);
                return address.Address == email;
            }
            catch
            {
                return false;
            }
        }

        private string GenerateVerificationCode()
        {
            return Random.Shared.Next(100000, 1000000).ToString();
        }
    }
}
