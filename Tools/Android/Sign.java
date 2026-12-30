import com.android.apksig.ApkSigner;
import com.android.apksig.ApkVerifier;

import java.io.ByteArrayInputStream;
import java.io.File;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Paths;
import java.security.KeyFactory;
import java.security.MessageDigest;
import java.security.PrivateKey;
import java.security.cert.CertificateFactory;
import java.security.cert.X509Certificate;
import java.security.spec.PKCS8EncodedKeySpec;
import java.util.Base64;
import java.util.Collections;

/**
 * Подпись APK и AAB официальной библиотекой Android (она лежит внутри bundletool).
 *   java -cp bundletool.jar Sign.java sign ключ.pem исходный готовый 26
 *   java -cp bundletool.jar Sign.java verify файл 26
 * В файле ключа лежат закрытый ключ и сертификат. Пароля у него нет, поэтому нигде не нужно его записывать.
 */
public final class Sign {
    public static void main(String[] a) throws Exception {
        if (a[0].equals("sign")) sign(new File(a[1]), new File(a[2]), new File(a[3]), Integer.parseInt(a[4]));
        else verify(new File(a[1]), Integer.parseInt(a[2]));
    }

    private static void sign(File key, File from, File to, int oldest) throws Exception {
        String pem = new String(Files.readAllBytes(key.toPath()), StandardCharsets.US_ASCII);
        PrivateKey secret = KeyFactory.getInstance("RSA").generatePrivate(new PKCS8EncodedKeySpec(part(pem, "PRIVATE KEY")));
        X509Certificate open = (X509Certificate) CertificateFactory.getInstance("X.509").generateCertificate(new ByteArrayInputStream(part(pem, "CERTIFICATE")));
        boolean bundle = to.getName().endsWith(".aab");
        ApkSigner.SignerConfig who = new ApkSigner.SignerConfig.Builder("NOVA", secret, Collections.singletonList(open)).build();
        // AAB подписывается как обычный архив Java, APK — современными схемами 2 и 3.
        new ApkSigner.Builder(Collections.singletonList(who)).setInputApk(from).setOutputApk(to).setMinSdkVersion(oldest)
                .setV1SigningEnabled(bundle).setV2SigningEnabled(!bundle).setV3SigningEnabled(!bundle).setV4SigningEnabled(false)
                .setDebuggableApkPermitted(true).build().sign();
        System.out.println(fingerprint(open));
    }

    private static void verify(File file, int oldest) throws Exception {
        ApkVerifier.Builder check = new ApkVerifier.Builder(file);
        if (oldest > 0) check.setMinCheckedPlatformVersion(oldest);
        ApkVerifier.Result r = check.build().verify();
        for (ApkVerifier.IssueWithParams e : r.getErrors()) System.out.println("ошибка: " + e);
        System.out.println("подпись верна: " + r.isVerified() + ", схема 1: " + r.isVerifiedUsingV1Scheme() + ", 2: " + r.isVerifiedUsingV2Scheme() + ", 3: " + r.isVerifiedUsingV3Scheme());
        for (X509Certificate c : r.getSignerCertificates()) System.out.println("SHA-256 сертификата: " + fingerprint(c));
        if (!r.isVerified()) System.exit(1);
    }

    private static byte[] part(String pem, String name) {
        String from = "-----BEGIN " + name + "-----", to = "-----END " + name + "-----";
        int a = pem.indexOf(from), b = pem.indexOf(to);
        if (a < 0 || b < 0) throw new IllegalArgumentException("В файле ключа нет части " + name);
        return Base64.getMimeDecoder().decode(pem.substring(a + from.length(), b));
    }

    private static String fingerprint(X509Certificate c) throws Exception {
        StringBuilder s = new StringBuilder();
        for (byte x : MessageDigest.getInstance("SHA-256").digest(c.getEncoded())) s.append(s.length() > 0 ? ":" : "").append(String.format("%02X", x));
        return s.toString();
    }
}
