namespace web.Components.Ui;

/// <summary>
/// The curated icon set. Only these icons are used, so every menu looks the same.
/// To add one: add a name here and its SVG in <see cref="IconPaths"/> (24×24, stroke-based, Feather style).
/// </summary>
public enum IconName
{
    // Navigation and modules
    Home,
    Calendar,
    Utensils,
    Carrot,
    ShoppingCart,
    List,
    CheckSquare,
    BookOpen,
    Settings,
    Users,
    User,
    Grid,
    Bell,
    Star,
    Heart,
    Droplet,
    Sparkles,
    Wand,
    GraduationCap,

    // Actions
    Plus,
    Minus,
    X,
    Check,
    Circle,
    Edit,
    Trash,
    Search,
    Refresh,
    Undo,
    ChevronLeft,
    ChevronRight,
    ChevronUp,
    ChevronDown,
    ChevronsDown,
    ArrowLeft,
    ArrowRight,
    MoreHorizontal,
    Power,
    Printer,

    // Status and feedback
    Info,
    CheckCircle,
    XCircle,
    AlertTriangle,
    AlertCircle,
    WifiOff,

    // Device, time and appearance
    Sun,
    Moon,
    Clock,
    MapPin,
    Link,
    Monitor,
    Smartphone,
    Server,
    Type,
    Eye,
    EyeOff,

    // Lists
    Clipboard,
    Archive,
    Copy,
    Lock,
    Unlock,
    Gift,
    FileText,
    Send,

    // Glucose: drawn for Family Hub in the same style (the skin as a line at the bottom)
    Sensor,
    InfusionSet,

    // Keyboard
    Keyboard,
    KeyboardOff,
    Backspace,
    Enter,
    Shift,
}
