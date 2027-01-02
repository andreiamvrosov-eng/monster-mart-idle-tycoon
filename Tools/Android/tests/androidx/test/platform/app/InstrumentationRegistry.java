package androidx.test.platform.app;

import android.app.Instrumentation;
import android.os.Bundle;

public final class InstrumentationRegistry {
    private static Instrumentation instance;
    private static Bundle arguments;

    private InstrumentationRegistry() { }

    public static Instrumentation getInstrumentation() { return instance; }

    public static Bundle getArguments() { return new Bundle(arguments); }

    public static void registerInstance(Instrumentation value, Bundle given) {
        instance = value;
        arguments = given != null ? new Bundle(given) : new Bundle();
    }
}
