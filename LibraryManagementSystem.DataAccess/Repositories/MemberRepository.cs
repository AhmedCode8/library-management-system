using LibraryManagementSystem.DataAccess.Contracts;

namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class MemberRepository : IMemberRepository
    {
        private readonly string _connectionString;

        // حقن التبعية: المستودع يطلب نص الاتصال ولا يبحث عنه بنفسه
        public MemberRepository(string connectionString)
        {
            // دفاع في العمق: رمي استثناء فوري إذا حاول أحدهم تمرير نص فارغ
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString, nameof(connectionString));

            _connectionString = connectionString;
        }
    }
}
