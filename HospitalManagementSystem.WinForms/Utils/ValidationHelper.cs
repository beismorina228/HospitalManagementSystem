using System;
using System.Linq;

namespace HospitalManagementSystem.WinForms.Utils
{
    public static class ValidationHelper
    {
        public static void Required(string value, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException($"{fieldName} is required.");
            }
        }

        public static void Positive(decimal value, string fieldName)
        {
            if (value < 0)
            {
                throw new ArgumentException($"{fieldName} cannot be negative.");
            }
        }

        public static void Positive(int value, string fieldName)
        {
            if (value < 0)
            {
                throw new ArgumentException($"{fieldName} cannot be negative.");
            }
        }

        public static void EnsureSelection(int value, string fieldName)
        {
            if (value <= 0)
            {
                throw new ArgumentException($"{fieldName} must be selected.");
            }
        }

        public static void OneOf(string value, string fieldName, params string[] options)
        {
            if (!options.Contains(value))
            {
                throw new ArgumentException($"{fieldName} has an invalid value.");
            }
        }
    }
}
