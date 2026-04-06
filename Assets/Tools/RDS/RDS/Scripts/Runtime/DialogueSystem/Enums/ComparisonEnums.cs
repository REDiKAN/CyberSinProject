namespace DialogueSystem
{
    public enum ComparisonType { Equal, NotEqual, Greater, Less, GreaterOrEqual, LessOrEqual }

    public enum StringComparisonType { Equal, NotEqual, IsNullOrEmpty }

    public enum OperatorType { Set, Add, Subtract, Multiply, Divide, Increment, Decrement }

    public enum VariableType { Int, String, Float, Bool }

    public enum StringOperatorType { Set, Append, Prepend, Clear }

    public enum FloatOperatorType { Set, Add, Subtract, Multiply, Divide }

    public enum BoolComparisonType { IsTrue, IsFalse }
    public enum BoolOperatorType { SetTrue, SetFalse, Toggle }
}
