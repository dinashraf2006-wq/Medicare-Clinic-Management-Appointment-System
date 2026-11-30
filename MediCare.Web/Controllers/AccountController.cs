using MediCare.Data.Entities;
using MediCare.Data.Repositories;
using MediCare.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Threading.Tasks;

namespace MediCare.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        private readonly IUnitOfWork _unitOfWork;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            IUnitOfWork unitOfWork)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _unitOfWork = unitOfWork;
        }

        private async Task PopulateRegistrationDropdownsAsync(RegisterViewModel model)
        {
            var desiredSpecializations = new[]
            {
        "Cardiology",
        "Dermatology",
        "Pediatrics",
        "Orthopedics",
        "Neurology",
        "Ophthalmology",
        "ENT",
        "Gynecology",
        "Psychiatry",
        "General Medicine"
    };

            var existingSpecs = await _unitOfWork.Specialization.GetAllWithDoctorsAsync();
            var existingNames = existingSpecs
                .Select(s => s.Name.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var addedAny = false;
            foreach (var name in desiredSpecializations)
            {
                if (!existingNames.Contains(name))
                {
                    await _unitOfWork.Specialization.AddAsync(new Specialization
                    {
                        Name = name
                    });
                    addedAny = true;
                }
            }

            if (addedAny)
            {
                await _unitOfWork.SaveChangesAsync();
                existingSpecs = await _unitOfWork.Specialization.GetAllWithDoctorsAsync();
            }

            model.Specializations = existingSpecs
                .OrderBy(s => s.Name)
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = s.Name
                })
                .ToList();

            var cityNames = new[]
            {
        "Cairo",
        "Giza",
        "Alexandria",
        "Ismailia",
        "Mansoura",
        "Tanta",
        "Port Said",
        "Suez",
        "Zagazig",
        "Assiut"
    };

            model.Cities = cityNames
                .Select(c => new SelectListItem
                {
                    Value = c,
                    Text = c
                })
                .ToList();
        }

        // ==================== GET: Register ====================
        [HttpGet]
        public async Task<IActionResult> Register(string? role = null)
        {
            var model = new RegisterViewModel
            {
                UserRole = string.Equals(role, "Doctor", StringComparison.OrdinalIgnoreCase)
            ? "Doctor"
            : "Patient"
            };
            await PopulateRegistrationDropdownsAsync(model);

            return View(model);
        }

        // ==================== POST: Register ====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (model.UserRole != "Doctor")
            {
                ModelState.Remove(nameof(model.SpecializationId));
                ModelState.Remove(nameof(model.City));
                ModelState.Remove(nameof(model.ConsultationFee));
            }
            else
            {
                if (model.SpecializationId <= 0)
                    ModelState.AddModelError(nameof(model.SpecializationId), "Please select a specialization.");
                if (string.IsNullOrWhiteSpace(model.City))
                    ModelState.AddModelError(nameof(model.City), "Please select a city.");
                if (model.ConsultationFee <= 0)
                    ModelState.AddModelError(nameof(model.ConsultationFee), "Please enter a consultation fee.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateRegistrationDropdownsAsync(model);
                return View(model);
            }

            // Check if this is an admin creation (from AdminInvitationController)
            var createAsAdmin = TempData["CreateAsAdmin"] as bool? == true;
            var requestedRole = model.UserRole;

            if (createAsAdmin)
            {
                requestedRole = "Admin";
                // Pre-fill from TempData if available
                if (string.IsNullOrEmpty(model.Email))
                    model.Email = TempData["AdminEmail"] as string;
                if (string.IsNullOrEmpty(model.FullName))
                    model.FullName = TempData["AdminFullName"] as string;
                if (string.IsNullOrEmpty(model.PhoneNumber))
                    model.PhoneNumber = TempData["AdminPhone"] as string;
                if (string.IsNullOrEmpty(model.Password))
                    model.Password = TempData["AdminPassword"] as string;
            }

            // Create new ApplicationUser instance using input data
            var user = new ApplicationUser
            {
                UserName = model.Email.Split('@')[0], // Use email prefix as username
                Email = model.Email,
                PhoneNumber = model.PhoneNumber,
                FullName = model.FullName ?? model.Email
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                // Ensure the selected role exists in the database
                if (!await _roleManager.RoleExistsAsync(requestedRole))
                {
                    await _roleManager.CreateAsync(new IdentityRole(requestedRole));
                }

                // Assign the user to the specified role
                await _userManager.AddToRoleAsync(user, requestedRole);

                // Ensure Doctor profile exists before signing in / redirecting to dashboard
                if (requestedRole == "Doctor")
                {
                    var existingDoctor = await _unitOfWork.Repository<Doctor>()
                        .FirstOrDefaultAsync(d => d.UserId == user.Id);

                    if (existingDoctor == null)
                    {
                        var defaultSpec = await _unitOfWork.Repository<Specialization>()
                            .FirstOrDefaultAsync(s => true);

                        var doctor = new Doctor
                        {
                            UserId = user.Id,
                            SpecializationId = model.SpecializationId,
                            City = model.City.Trim(),
                            ConsultationFee = model.ConsultationFee
                        };

                        await _unitOfWork.Repository<Doctor>().AddAsync(doctor);
                        await _unitOfWork.SaveChangesAsync();
                    }
                }
                else if (requestedRole == "Patient")
                {
                    var existingPatient = await _unitOfWork.Repository<Patient>()
                        .FirstOrDefaultAsync(p => p.UserId == user.Id);

                    if (existingPatient == null)
                    {
                        var patient = new Patient
                        {
                            UserId = user.Id
                        };

                        await _unitOfWork.Repository<Patient>().AddAsync(patient);
                        await _unitOfWork.SaveChangesAsync();
                    }
                }
                // Automatically sign in the user after successful registration
                await _signInManager.SignInAsync(user, isPersistent: false);

                // Redirect user based on their assigned role
                if (requestedRole == "Doctor")
                {
                    return RedirectToAction("Index", "DoctorDashboard"); // Doctor Dashboard
                }
                else if (requestedRole == "Admin")
                {
                    return RedirectToAction("Dashboard", "Admin"); // Admin Dashboard
                }
                else if (requestedRole == "Patient")
                {
                    return RedirectToAction("Index", "PatientDashboard"); // Patient Dashboard
                }

                return RedirectToAction("Index", "Home"); // Default to home
            }

            // Add errors to ModelState if registration fails
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            await PopulateRegistrationDropdownsAsync(model);
            return View(model);
        }

        // ==================== GET: Login ====================
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // ==================== POST: Login ====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
                return View(model);

            // Find user by email address
            var user = await _userManager.FindByEmailAsync(model.EmailOrPhone);
            if (user == null)
            {
                // Fallback to find user by username if email lookup fails
                user = await _userManager.FindByNameAsync(model.EmailOrPhone);
            }

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "User not found. Please check your email/phone.");
                return View(model);
            }

            // Attempt to sign in using password and remember me option
            var result = await _signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: false);

            if (result.Succeeded)
            {
                // Redirect user according to their role permissions
                if (await _userManager.IsInRoleAsync(user, "Doctor"))
                {
                    var doctorProfile = await _unitOfWork.Repository<Doctor>()
                        .FirstOrDefaultAsync(d => d.UserId == user.Id);

                    if (doctorProfile == null)
                    {
                        var defaultSpec = await _unitOfWork.Repository<Specialization>()
                            .FirstOrDefaultAsync(s => true);

                        await _unitOfWork.Repository<Doctor>().AddAsync(new Doctor
                        {
                            UserId = user.Id,
                            SpecializationId = defaultSpec?.Id ?? 1,
                            City = string.Empty,
                            ConsultationFee = 0m
                        });
                        await _unitOfWork.SaveChangesAsync();
                    }

                    return RedirectToAction("Index", "DoctorDashboard");
                }
                else if (await _userManager.IsInRoleAsync(user, "Patient"))
                {
                    var patientProfile = await _unitOfWork.Repository<Patient>()
                        .FirstOrDefaultAsync(p => p.UserId == user.Id);

                    if (patientProfile == null)
                    {
                        await _unitOfWork.Repository<Patient>().AddAsync(new Patient
                        {
                            UserId = user.Id
                        });
                        await _unitOfWork.SaveChangesAsync();
                    }

                    if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                    {
                        return LocalRedirect(returnUrl);
                    }

                    return RedirectToAction("Index", "PatientDashboard");
                }
                else if (await _userManager.IsInRoleAsync(user, "Admin"))
                {
                    return RedirectToAction("Dashboard", "Admin");
                }

                return RedirectToAction("Index", "Home");
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, "Account is locked out.");
            }
            else if (result.IsNotAllowed)
            {
                ModelState.AddModelError(string.Empty, "Account is not allowed to sign in. Please confirm your email.");
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Invalid email or password.");
            }

            return View(model);
        }

        // ==================== POST: Logout ====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        // ==================== GET: LogoutConfirmation ====================
        [HttpGet]
        public IActionResult LogoutConfirmation()
        {
            return RedirectToAction("Index", "Home");
        }
    }
}