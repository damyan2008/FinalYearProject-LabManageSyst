namespace Diplomna.Data.Common
{
    public static class DataConstants
    {
        // User
        public const int UserFirstNameMaxLength = 50;
        public const int UserLastNameMaxLength = 50;

        // Lab
        public const int LabNameMinLength = 2;
        public const int LabNameMaxLength = 100;
        public const int LabDescriptionMaxLength = 1000;

        // Item
        public const int ItemNameMinLength = 2;
        public const int ItemNameMaxLength = 100;
        public const int ItemDescriptionMaxLength = 1000;
        public const int ItemBrandMaxLength = 100;
        public const int ItemImageUrlMaxLength = 2048;
        public const int ItemQuantityMin = 0;

        // Shopping list ("To Buy" list)
        public const int ShoppingListItemNameMaxLength = ItemNameMaxLength;
        public const int ShoppingListItemQuantityMin = 1;

        // Deletion request
        public const int DeletionRequestReasonMaxLength = 500;

        // Lesson
        public const int LessonTitleMinLength = 3;
        public const int LessonTitleMaxLength = 150;
        public const int LessonContentMaxLength = 20000;

        // Shared
        public const string DecimalColumnType = "decimal(18,2)";
    }
}
