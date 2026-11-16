using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.Business.Contracts;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.UI.Menus
{
    /// <summary>
    /// Interactive console menu providing full coverage of IMemberService and IMemberTypeService operations.
    /// </summary>
    public class MainMenu
    {
        private readonly IMemberService _memberService;
        private readonly IMemberTypeService _memberTypeService;

        public MainMenu(IMemberService memberService, IMemberTypeService memberTypeService)
        {
            ArgumentNullException.ThrowIfNull(memberService, nameof(memberService));
            ArgumentNullException.ThrowIfNull(memberTypeService, nameof(memberTypeService));

            _memberService = memberService;
            _memberTypeService = memberTypeService;
        }

        /// <summary>
        /// Runs the continuous interactive menu loop until the user chooses to exit.
        /// </summary>
        public void Run()
        {
            bool isRunning = true;

            while (isRunning)
            {
                ConsoleHelper.ClearScreen();
                RenderMenuOptions();

                System.Console.Write("Select an option [0-10]: ");
                string? choice = System.Console.ReadLine()?.Trim();

                if (choice == null)
                {
                    break;
                }

                if (choice == "0")
                {
                    isRunning = false;
                    System.Console.WriteLine("Exiting Library Management System. Goodbye!");
                    continue;
                }

                ConsoleHelper.ClearScreen();

                try
                {
                    ExecuteOption(choice);
                }
                catch (Exception ex)
                {
                    ConsoleHelper.PrintException(ex);
                }

                ConsoleHelper.Pause();
            }
        }

        private static void RenderMenuOptions()
        {
            ConsoleHelper.PrintHeader("LIBRARY MANAGEMENT SYSTEM - INTERACTIVE TEST CONSOLE");

            System.Console.ForegroundColor = ConsoleColor.Yellow;
            System.Console.WriteLine("  --- Membership Type Policy Operations (IMemberTypeService) ---");
            System.Console.ResetColor();
            System.Console.WriteLine("   1. List All Membership Policies          (GetAllPolicies)");
            System.Console.WriteLine("   2. Create New Membership Policy          (CreatePolicy)");
            System.Console.WriteLine("   3. Update Existing Membership Policy     (UpdatePolicy)");
            System.Console.WriteLine("   4. Delete Membership Policy              (DeletePolicy)");
            System.Console.WriteLine();

            System.Console.ForegroundColor = ConsoleColor.Yellow;
            System.Console.WriteLine("  --- Member Operations (IMemberService) ---");
            System.Console.ResetColor();
            System.Console.WriteLine("   5. [OP-01] Register New Member           (RegisterNewMember)");
            System.Console.WriteLine("   6. [OP-02] Validate & Refresh Eligibility (ValidateAndRefreshEligibility)");
            System.Console.WriteLine("   7. Update Member Profile                 (UpdateMemberProfile)");
            System.Console.WriteLine("   8. Renew Member Card                     (RenewMemberCard)");
            System.Console.WriteLine("   9. Change Member Status Manually         (ChangeMemberStatus)");
            System.Console.WriteLine("  10. Search Members Catalog                (SearchMembersCatalog)");
            System.Console.WriteLine();

            System.Console.WriteLine("   0. Exit Application");
            System.Console.WriteLine("----------------------------------------------------------------------");
        }

        private void ExecuteOption(string choice)
        {
            switch (choice)
            {
                case "1":
                    HandleGetAllPolicies();
                    break;
                case "2":
                    HandleCreatePolicy();
                    break;
                case "3":
                    HandleUpdatePolicy();
                    break;
                case "4":
                    HandleDeletePolicy();
                    break;
                case "5":
                    HandleRegisterNewMember();
                    break;
                case "6":
                    HandleValidateAndRefreshEligibility();
                    break;
                case "7":
                    HandleUpdateMemberProfile();
                    break;
                case "8":
                    HandleRenewMemberCard();
                    break;
                case "9":
                    HandleChangeMemberStatus();
                    break;
                case "10":
                    HandleSearchMembersCatalog();
                    break;
                default:
                    ConsoleHelper.PrintWarning($"Unrecognized menu option '{choice}'. Please choose between 0 and 10.");
                    break;
            }
        }

        // =====================================================================
        // IMemberTypeService Handlers
        // =====================================================================

        private void HandleGetAllPolicies()
        {
            ConsoleHelper.PrintHeader("1. List All Membership Policies (GetAllPolicies)");

            var policies = _memberTypeService.GetAllPolicies().ToList();
            if (policies.Count == 0)
            {
                ConsoleHelper.PrintWarning("No membership policies found.");
                return;
            }

            System.Console.WriteLine($"{"ID",-5} | {"Type Name",-28} | {"Max Books",-10} | {"Loan Days",-10} | {"Daily Fine",-12} | {"Max Renewals",-12}");
            System.Console.WriteLine(new string('-', 90));

            foreach (var policy in policies)
            {
                System.Console.WriteLine(
                    $"{policy.TypeId,-5} | {policy.TypeName,-28} | {policy.MaxBooksAllowed,-10} | {policy.LoanDurationDays,-10} | {policy.DailyFineAmount,-12:F2} | {policy.MaxRenewals,-12}");
            }
        }

        private void HandleCreatePolicy()
        {
            ConsoleHelper.PrintHeader("2. Create New Membership Policy (CreatePolicy)");

            var dto = new MemberTypeDTO
            {
                TypeName = ConsoleHelper.ReadRequiredString("Policy Type Name"),
                MaxBooksAllowed = ConsoleHelper.ReadInt("Max Books Allowed (> 0)"),
                LoanDurationDays = ConsoleHelper.ReadInt("Loan Duration in Days (> 0)"),
                DailyFineAmount = ConsoleHelper.ReadDecimal("Daily Fine Amount (>= 0)"),
                MaxRenewals = ConsoleHelper.ReadInt("Maximum Renewals (>= 0)")
            };

            Result<int> result = _memberTypeService.CreatePolicy(dto);
            ConsoleHelper.PrintResult(result, $"Membership policy created successfully with TypeId = {result.Value}.");
        }

        private void HandleUpdatePolicy()
        {
            ConsoleHelper.PrintHeader("3. Update Existing Membership Policy (UpdatePolicy)");

            var dto = new MemberTypeDTO
            {
                TypeId = ConsoleHelper.ReadInt("Target TypeId to Update"),
                TypeName = ConsoleHelper.ReadRequiredString("New Policy Type Name"),
                MaxBooksAllowed = ConsoleHelper.ReadInt("Max Books Allowed (> 0)"),
                LoanDurationDays = ConsoleHelper.ReadInt("Loan Duration in Days (> 0)"),
                DailyFineAmount = ConsoleHelper.ReadDecimal("Daily Fine Amount (>= 0)"),
                MaxRenewals = ConsoleHelper.ReadInt("Maximum Renewals (>= 0)")
            };

            Result result = _memberTypeService.UpdatePolicy(dto);
            ConsoleHelper.PrintResult(result, $"Membership policy (TypeId = {dto.TypeId}) updated successfully.");
        }

        private void HandleDeletePolicy()
        {
            ConsoleHelper.PrintHeader("4. Delete Membership Policy (DeletePolicy)");

            int typeId = ConsoleHelper.ReadInt("Target TypeId to Delete");
            Result result = _memberTypeService.DeletePolicy(typeId);
            ConsoleHelper.PrintResult(result, $"Membership policy (TypeId = {typeId}) deleted successfully.");
        }

        // =====================================================================
        // IMemberService Handlers
        // =====================================================================

        private void HandleRegisterNewMember()
        {
            ConsoleHelper.PrintHeader("5. [OP-01] Register New Member (RegisterNewMember)");

            var dto = new MemberDTO
            {
                UniversityId = ConsoleHelper.ReadRequiredString("University ID"),
                FullName = ConsoleHelper.ReadRequiredString("Full Name"),
                Email = ConsoleHelper.ReadRequiredString("Email Address"),
                PhoneNumber = ConsoleHelper.ReadOptionalString("Phone Number"),
                Address = ConsoleHelper.ReadOptionalString("Address"),
                Gender = ConsoleHelper.ReadOptionalGender("Gender"),
                TypeId = ConsoleHelper.ReadInt("Membership TypeId"),
                ExpiryDate = ConsoleHelper.ReadDate("Membership Expiry Date")
            };

            Result<int> result = _memberService.RegisterNewMember(dto);
            ConsoleHelper.PrintResult(result, $"Member registered successfully with MemberId = {result.Value}.");
        }

        private void HandleValidateAndRefreshEligibility()
        {
            ConsoleHelper.PrintHeader("6. [OP-02] Validate & Refresh Eligibility (ValidateAndRefreshEligibility)");

            int memberId = ConsoleHelper.ReadInt("Member ID");
            Result<MemberCreditSnapshotDTO> result = _memberService.ValidateAndRefreshEligibility(memberId);

            ConsoleHelper.PrintResult(result, "Member is eligible for borrowing operations.");

            if (result.IsSuccess && result.Value != null)
            {
                MemberCreditSnapshotDTO snapshot = result.Value;
                System.Console.WriteLine();
                System.Console.WriteLine("--- Member & Credit Policy Snapshot ---");
                System.Console.WriteLine($"  Member ID         : {snapshot.MemberId}");
                System.Console.WriteLine($"  University ID     : {snapshot.UniversityId}");
                System.Console.WriteLine($"  Full Name         : {snapshot.FullName}");
                System.Console.WriteLine($"  Email             : {snapshot.Email}");
                System.Console.WriteLine($"  Status            : {snapshot.Status}");
                System.Console.WriteLine($"  Expiry Date       : {snapshot.ExpiryDate:yyyy-MM-dd}");
                System.Console.WriteLine($"  Policy Type       : [{snapshot.TypeId}] {snapshot.TypeName}");
                System.Console.WriteLine($"  Max Books Allowed : {snapshot.MaxBooksAllowed}");
                System.Console.WriteLine($"  Loan Duration     : {snapshot.LoanDurationDays} days");
                System.Console.WriteLine($"  Daily Fine Amount : {snapshot.DailyFineAmount:F2}");
                System.Console.WriteLine($"  Max Renewals      : {snapshot.MaxRenewals}");
            }
        }

        private void HandleUpdateMemberProfile()
        {
            ConsoleHelper.PrintHeader("7. Update Member Profile (UpdateMemberProfile)");

            var dto = new MemberDTO
            {
                MemberId = ConsoleHelper.ReadInt("Target Member ID"),
                UniversityId = ConsoleHelper.ReadRequiredString("University ID"),
                FullName = ConsoleHelper.ReadRequiredString("Full Name"),
                Email = ConsoleHelper.ReadRequiredString("Email Address"),
                PhoneNumber = ConsoleHelper.ReadOptionalString("Phone Number"),
                Address = ConsoleHelper.ReadOptionalString("Address"),
                Gender = ConsoleHelper.ReadOptionalGender("Gender"),
                TypeId = ConsoleHelper.ReadInt("Membership TypeId")
            };

            Result result = _memberService.UpdateMemberProfile(dto);
            ConsoleHelper.PrintResult(result, $"Member profile (MemberId = {dto.MemberId}) updated successfully.");
        }

        private void HandleRenewMemberCard()
        {
            ConsoleHelper.PrintHeader("8. Renew Member Card (RenewMemberCard)");

            int memberId = ConsoleHelper.ReadInt("Target Member ID");
            DateTime newExpiryDate = ConsoleHelper.ReadDate("New Expiry Date");

            Result result = _memberService.RenewMemberCard(memberId, newExpiryDate);
            ConsoleHelper.PrintResult(result, $"Membership card for MemberId = {memberId} renewed until {newExpiryDate:yyyy-MM-dd}.");
        }

        private void HandleChangeMemberStatus()
        {
            ConsoleHelper.PrintHeader("9. Change Member Status Manually (ChangeMemberStatus)");

            int memberId = ConsoleHelper.ReadInt("Target Member ID");
            string newStatus = ConsoleHelper.ReadRequiredString("New Status (e.g., ACTIVE, SUSPENDED, EXPIRED)").ToUpperInvariant();

            Result result = _memberService.ChangeMemberStatus(memberId, newStatus);
            ConsoleHelper.PrintResult(result, $"Status for MemberId = {memberId} updated to '{newStatus}'.");
        }

        private void HandleSearchMembersCatalog()
        {
            ConsoleHelper.PrintHeader("10. Search Members Catalog (SearchMembersCatalog)");

            string? searchTerm = ConsoleHelper.ReadOptionalString("Search Term (Name, University ID, or Email)");
            string? statusFilter = ConsoleHelper.ReadOptionalString("Status Filter (ACTIVE, SUSPENDED, EXPIRED)")?.ToUpperInvariant();
            int? typeIdFilter = ConsoleHelper.ReadOptionalInt("Membership TypeId Filter");

            var members = _memberService.SearchMembersCatalog(searchTerm, statusFilter, typeIdFilter).ToList();

            System.Console.WriteLine();
            if (members.Count == 0)
            {
                ConsoleHelper.PrintWarning("No matching members found.");
                return;
            }

            System.Console.WriteLine($"{"ID",-5} | {"University ID",-15} | {"Full Name",-25} | {"Email",-28} | {"TypeId",-6} | {"Status",-10} | {"Expiry",-10}");
            System.Console.WriteLine(new string('-', 115));

            foreach (var member in members)
            {
                System.Console.WriteLine(
                    $"{member.MemberId,-5} | {member.UniversityId,-15} | {member.FullName,-25} | {member.Email,-28} | {member.TypeId,-6} | {member.Status,-10} | {member.ExpiryDate:yyyy-MM-dd}");
            }
        }
    }
}
