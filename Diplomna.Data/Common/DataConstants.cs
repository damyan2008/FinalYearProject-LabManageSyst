namespace Diplomna.Data.Common
{
    public static class DataConstants
    {
        // User
        public const int UserFirstNameMaxLength = 50;
        public const int UserLastNameMaxLength = 50;
        public const int UserNameMinLength = 3;
        public const int UserNameMaxLength = 50;
        public const int UserEmailMaxLength = 256;
        public const int PasswordMinLength = 6;
        public const int PasswordMaxLength = 100;

        // Lab
        public const int LabNameMinLength = 2;
        public const int LabNameMaxLength = 100;
        public const int LabDescriptionMaxLength = 1000;

        // Sector
        public const int SectorNameMinLength = 1;
        public const int SectorNameMaxLength = 100;
        public const int SectorDescriptionMaxLength = 500;

        // Item
        public const int ItemNameMinLength = 1;
        public const int ItemNameMaxLength = 100;
        public const int ItemDescriptionMaxLength = 1000;
        public const int ItemBrandMaxLength = 100;
        public const int ItemImageUrlMaxLength = 2048;
        public const int ItemQuantityMin = 1;

        // Every unit is its own row, so one add/buy is capped.
        public const int ItemQuantityMax = 500;
        public const double ItemPriceMax = 10_000_000;

        // Image uploads
        public const long ImageMaxBytes = 5 * 1024 * 1024;

        // Only images uploaded through the API are accepted as item images.
        public const string UploadedImageUrlPattern = @"^/uploads/[a-f0-9]{32}\.(jpg|png|webp|gif)$";

        // Shopping list ("To Buy" list)
        public const int ShoppingListItemNameMaxLength = ItemNameMaxLength;
        public const int ShoppingListItemQuantityMin = 1;

        // Spreadsheet import into the to-buy list
        public const long SpreadsheetMaxBytes = 5 * 1024 * 1024;
        public const int SpreadsheetMaxRows = 500;

        // Autobuy settings
        public const int AutoBuyNameMaxLength = 100;
        public const int AutoBuyTimeZoneMaxLength = 100;
        public const int AutoBuyMaxItems = 200;

        // Deletion request
        public const int DeletionRequestReasonMaxLength = 500;

        // Lesson
        public const int LessonTitleMinLength = 3;
        public const int LessonTitleMaxLength = 150;
        public const int LessonContentMaxLength = 20000;

        // Notification
        public const int NotificationMessageMaxLength = 500;

        // User search (invite suggestions)
        public const int UserSearchMaxResults = 8;

        // Shared
        public const string DecimalColumnType = "decimal(18,2)";
    }
}
