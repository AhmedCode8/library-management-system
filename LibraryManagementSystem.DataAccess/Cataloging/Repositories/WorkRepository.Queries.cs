namespace LibraryManagementSystem.DataAccess.Repositories
{
    public partial class WorkRepository
    {
        // 1. [إلزامي] إدراج عمل فكري جديد
        private const string InsertWorkQuery = @"
            INSERT INTO dbo.work
            (
                title,
                parent_work_id,
                publication_year,
                language,
                description,
                subject_classification,
                dewey_decimal,
                content_type,
                is_active,
                created_at
            )
            VALUES
            (
                @Title,
                @ParentWorkId,
                @PublicationYear,
                @Language,
                @Description,
                @SubjectClassification,
                @DeweyDecimal,
                @ContentType,
                @IsActive,
                @CreatedAt
            );
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        // 2. [إلزامي] تحديث البيانات الوصفية والربط الأبوي
        private const string UpdateWorkQuery = @"
            UPDATE dbo.work
            SET
                title = @Title,
                parent_work_id = @ParentWorkId,
                publication_year = @PublicationYear,
                language = @Language,
                description = @Description,
                subject_classification = @SubjectClassification,
                dewey_decimal = @DeweyDecimal,
                updated_at = GETDATE()
            WHERE work_id = @WorkId
              AND is_active = 1;";

        // 3. [متوسط الأهمية] فك الارتباط الأبوي وتحويل الفرع إلى جذر
        private const string DetachFromParentQuery = @"
            UPDATE dbo.work
            SET
                parent_work_id = NULL,
                updated_at = GETDATE()
            WHERE work_id = @WorkId AND is_active = 1;";


        // 4. [إلزامي] فحص وجود العمل الأب ونشاطه
        private const string ExistsAndIsActiveQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.work
                    WHERE work_id = @WorkId AND is_active = 1
                )
                THEN 1 ELSE 0
            END;";

        // 5. [إلزامي] كاشف الحلقات الشجرية المغلقة (Recursive CTE)
        private const string CreatesCircularReferenceQuery = @"
            WITH AncestorChain AS (
                -- Anchor member: get the proposed parent
                SELECT work_id, parent_work_id, 1 AS depth
                FROM dbo.work
                WHERE work_id = @TargetParentId

                UNION ALL

                -- Recursive member: climb up the tree hierarchy
                SELECT w.work_id, w.parent_work_id, ac.depth + 1
                FROM dbo.work w
                INNER JOIN AncestorChain ac ON w.work_id = ac.parent_work_id
                WHERE ac.depth < 100
            )


            SELECT CASE
                WHEN EXISTS (SELECT 1 FROM AncestorChain WHERE work_id = @WorkId)
                THEN 1 ELSE 0
            END
            OPTION (MAXRECURSION 100);";

        // 6. [إلزامي] جلب بصمة التوجيه والنشاط (قراءة سريعة لعمودين خفيفين فقط)
        private const string GetWorkRoutingSnapshotQuery = @"
            SELECT content_type, is_active
            FROM dbo.work
            WHERE work_id = @WorkId;";

        // 7. [مهم جداً] فحص تكرار العنوان تحت نفس الأب
        private const string IsTitleTakenUnderParentQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.work
                    WHERE title = @Title
                      AND content_type = @ContentType
                      AND ((@ParentWorkId IS NULL AND parent_work_id IS NULL) OR parent_work_id = @ParentWorkId)
                      AND (@ExcludeWorkId IS NULL OR work_id <> @ExcludeWorkId)
                )
                THEN 1 ELSE 0
            END;";



        // 8. [إلزامي] جلب العمل الفكري بالمعرف (السجل الكامل 12 عموداً)
        private const string GetByIdQuery = @"
            SELECT
                work_id, title, parent_work_id, publication_year, language,
                description, subject_classification, dewey_decimal,
                content_type, is_active, created_at, updated_at
            FROM dbo.work
            WHERE work_id = @WorkId;";

        // 9. [مهم جداً] جلب الأبناء المباشرين لعمل أب
        private const string GetDirectChildWorksQuery = @"
            SELECT
                work_id, title, parent_work_id, publication_year, language,
                description, subject_classification, dewey_decimal,
                content_type, is_active, created_at, updated_at
            FROM dbo.work
            WHERE parent_work_id = @ParentWorkId
              AND (@ActiveOnly = 0 OR is_active = 1)
            ORDER BY title ASC;";

        // 10. [متوسط الأهمية] جلب مسار الآباء التصاعدي (Breadcrumb Recursive CTE)
        private const string GetWorkAncestorsBreadcrumbQuery = @"
            WITH AncestorPath AS (
                SELECT work_id, title, parent_work_id, 0 AS depth_level
                FROM dbo.work
                WHERE work_id = @WorkId

                UNION ALL

                SELECT w.work_id, w.title, w.parent_work_id, ap.depth_level + 1
                FROM dbo.work w
                INNER JOIN AncestorPath ap ON w.work_id = ap.parent_work_id
            )
            SELECT work_id, title, depth_level
            FROM AncestorPath
            ORDER BY depth_level DESC;";

        // 11. [تكميلي/اختياري] جلب الشجرة الفرعية الكاملة تنازلياً (Subtree Descendants)
        private const string GetFullSubtreeDescendantsQuery = @"
            WITH SubtreeCTE AS (
                SELECT work_id, title, parent_work_id, 1 AS level
                FROM dbo.work
                WHERE parent_work_id = @RootWorkId AND is_active = 1

                UNION ALL

                SELECT w.work_id, w.title, w.parent_work_id, st.level + 1
                FROM dbo.work w
                INNER JOIN SubtreeCTE st ON w.parent_work_id = st.work_id
                WHERE w.is_active = 1
            )
            SELECT work_id, title, parent_work_id, level
            FROM SubtreeCTE
            ORDER BY level ASC, title ASC;";



        // 12. [إلزامي] البحث الشامل في فهرس الأعمال
        private const string SearchWorksQuery = @"
            SELECT
                work_id, title, parent_work_id, publication_year, language,
                description, subject_classification, dewey_decimal,
                content_type, is_active, created_at, updated_at
            FROM dbo.work
            WHERE (@SearchTerm IS NULL
                   OR title LIKE '%' + @SearchTerm + '%'
                   OR subject_classification LIKE '%' + @SearchTerm + '%'
                   OR dewey_decimal LIKE '%' + @SearchTerm + '%')
              AND (@ContentType IS NULL OR content_type = @ContentType)
              AND (@IsActive IS NULL OR is_active = @IsActive)
            ORDER BY title ASC;";

        // 13. [متوسط الأهمية] جلب قائمة الآباء المؤهلين للاختيار في الواجهة (Tree Selector)
        private const string GetEligibleParentsLookupQuery = @"
            SELECT work_id, title, content_type
            FROM dbo.work
            WHERE is_active = 1
              AND (@ExcludeWorkId IS NULL OR work_id <> @ExcludeWorkId)
              AND (@SearchTerm IS NULL OR title LIKE '%' + @SearchTerm + '%')
            ORDER BY title ASC;";

        // 14. [تكميلي/اختياري] فحص وجود أبناء نشطين (تمهيداً للتعطيل المنطقي في OP-12)
        private const string HasActiveChildWorksQuery = @"
            SELECT CASE
                WHEN EXISTS (
                    SELECT 1
                    FROM dbo.work
                    WHERE parent_work_id = @WorkId AND is_active = 1
                )
                THEN 1 ELSE 0
            END;";

    }
}
