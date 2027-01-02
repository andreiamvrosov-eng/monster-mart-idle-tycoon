package androidx.test.runner.intent;

public final class IntentStubberRegistry {
    private IntentStubberRegistry() { }

    public static boolean isLoaded() { return false; }

    public static IntentStubber getInstance() { return null; }
}
