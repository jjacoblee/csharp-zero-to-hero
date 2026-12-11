from lib import *


class S08E1a(Sol):
    title = "08 · Solution 1 · SmtpOptions: a typed settings class"
    goal = 'Traced with the configuration  "Smtp": { "Host": "mail.test", "Port": 2525 }'
    module, anchor = "08", "sealed class SmtpOptions"
    steps = [
        ("SectionName", "The name of the configuration section lives next to the class that mirrors it. No magic strings elsewhere.", 'SectionName = "Smtp"'),
        ("string? Host", "A plain property. Binding fills it from the key Smtp:Host.", 'Host = "mail.test"'),
        ("[Required]", "The attribute is a rule: this value must be present. It is checked by the validation step.", "Host missing?  -> validation error"),
        ("int Port", "A default value in code applies when the configuration says nothing.", "Port = 2525   (25 if not configured)"),
        ("[Range", "Another rule: a port number outside 1..65535 is rejected.", "Port = 70000  -> validation error"),
    ]
    why = [
        "An options class turns loose text settings into typed, named properties. The rest of the code never parses strings or remembers key names.",
        "Rules written as attributes sit beside the property they protect, and they produce readable error messages for free.",
    ]


class S08E1b(Sol):
    title = "08 · Solution 1 · AddSmtp: bind, validate, fail early"
    goal = "What each line of the registration adds"
    module, anchor = "08", "AddSmtp("
    steps = [
        ("AddOptions<SmtpOptions>", "Start describing how SmtpOptions gets its values.", "SmtpOptions: (empty)"),
        (".Bind(", "Bind copies matching keys of the \"Smtp\" section onto the properties, converting text to int.", 'Host = "mail.test"\nPort = 2525'),
        ("ValidateDataAnnotations", "Switch on the [Required] and [Range] rules.", "rules: on"),
        ("ValidateOnStart", "Run the rules when the application STARTS, not when the options are first used.", "bad config = app does not start"),
        ("AddSingleton<SmtpSender>", "SmtpSender takes IOptions<SmtpOptions> in its constructor and reads .Value.", 'Endpoint = "mail.test:2525"'),
    ]
    why = [
        "Without `ValidateOnStart` a missing host is only discovered when the first email is sent, perhaps at night, days after deployment. With it, the deployment itself fails, immediately and visibly.",
        "`IOptions<T>` is the simplest of the three options interfaces: the values are read once and never change.",
    ]


class S08E2(Sol):
    title = "08 · Solution 2 · FeatureFlags.Read"
    goal = 'Traced with  "Features": { "NewCheckout": "true", "Beta": "maybe" }'
    module, anchor = "08", "Dictionary<string, bool> Read("
    steps = [
        ('GetSection("Features")', "Configuration is a tree of text values. GetSection moves to one branch of it.", "section = Features"),
        ("GetChildren", "GetChildren lists the entries directly under that branch, whatever they are called.", "children:\n  NewCheckout = \"true\"\n  Beta = \"maybe\""),
        ("ToDictionary", "The key of each child becomes the dictionary key.", "keys: NewCheckout, Beta"),
        ("bool.TryParse", "The value is text. TryParse turns \"true\" into true...", "NewCheckout: true"),
        ("bool.TryParse", "...and for anything unreadable, TryParse returns false, so the flag is simply off.", "Beta: false\nresult = { NewCheckout: true, Beta: false }"),
    ]
    why = [
        "The code does not know the flag names in advance. New flags can be added in configuration alone.",
        "`TryParse(...) && on` makes garbage safe: an unreadable value turns a feature **off**, never on by accident.",
        "A missing `Features` section yields no children and therefore an empty dictionary. No null checks needed.",
    ]


class S08E3(Sol):
    title = "08 · Solution 3 · AddPaymentProviders"
    goal = "Two differently configured copies of the same options class"
    module, anchor = "08", "AddPaymentProviders("
    steps = [
        ('"Stripe"', "Configure<T>(name, section) creates a NAMED set of options, filled from its own section.", 'PaymentOptions "Stripe"\n  BaseUrl = https://api.stripe.test'),
        ('"Paypal"', "A second named set, same class, different section.", 'PaymentOptions "Stripe"\nPaymentOptions "Paypal"\n  BaseUrl = https://api.paypal.test'),
        ("PaymentClientFactory", "The factory takes IOptionsMonitor<PaymentOptions>, which can look options up by name.", "options.Get(name)"),
        ("PaymentClientFactory", "Describe(\"Stripe\") calls options.Get(\"Stripe\") and reads its BaseUrl.", '"Stripe -> https://api.stripe.test"'),
    ]
    why = [
        "Named options avoid `StripeOptions` and `PaypalOptions` classes that would be identical except for their name.",
        "`IOptions<T>` only knows the unnamed default. `IOptionsMonitor<T>` (or `IOptionsSnapshot<T>`) has `Get(name)`.",
    ]


class S08E4(Sol):
    title = "08 · Solution 4 · RetryOptionsValidator"
    goal = "Traced with MaxAttempts = 20, BaseDelay = 10 s, MaxDelay = 5 s"
    module, anchor = "08", "class RetryOptionsValidator"
    steps = [
        ("IValidateOptions<RetryOptions>", "A validator class is for rules that attributes cannot express, such as comparing two properties.", "options = (20, 10 s, 5 s)"),
        ("new List<string>", "Collect ALL problems instead of stopping at the first.", "failures = [ ]"),
        ("is < 1 or > 10", "Rule 1: a sensible range.", 'failures = ["MaxAttempts must be between 1 and 10."]'),
        ("MaxDelay < options.BaseDelay", "Rule 2 compares two settings with each other: the reason this class exists.", "failures = [ ..., \"MaxDelay must not be less than BaseDelay.\" ]"),
        ("failures.Count == 0", "No failures: Success. Otherwise Fail with the whole list.", "Fail(2 messages)"),
    ]
    why = [
        "Reporting every problem at once saves the person fixing the configuration from a fix-restart-fix loop.",
        "The validator is registered as `IValidateOptions<RetryOptions>`; the options system finds and runs every registered validator automatically.",
        "Validation runs when the options are first read, and the failure surfaces as an `OptionsValidationException` listing the messages.",
    ]


class S08E5(Sol):
    title = "08 · Solution 5 · LiveGreeter"
    goal = 'Traced with Greeting:Text = "Hello", changed to "Hi" while the app runs'
    module, anchor = "08", "class LiveGreeter("
    steps = [
        ("IOptionsMonitor<GreetingOptions>", "The class is a singleton, yet it must notice configuration changes. So it takes the MONITOR, not a fixed copy.", 'configured Text = "Hello"'),
        ("CurrentValue", "CurrentValue is read at the moment of each call.", 'Greet("Ada") = "Hello, Ada!"'),
        ("CurrentValue", "Someone edits the configuration file. The monitor reloads the options in the background.", 'configured Text = "Hi"'),
        ("CurrentValue", "The next call reads CurrentValue again and sees the new text. No restart.", 'Greet("Ada") = "Hi, Ada!"'),
    ]
    why = [
        "`IOptions<T>` in a singleton would keep the first value forever. `IOptionsSnapshot<T>` is scoped and cannot be injected into a singleton at all. `IOptionsMonitor<T>` is the one built for this case.",
        "Do **not** copy `options.CurrentValue` into a field in the constructor: that would freeze it again. Read it where you use it.",
    ]
