package com.boutiquemanager.common.storage;

import org.springframework.stereotype.Service;

import java.io.IOException;
import java.io.InputStream;
import java.nio.file.Files;
import java.nio.file.Path;
import java.nio.file.Paths;
import java.nio.file.StandardCopyOption;
import java.util.UUID;

/**
 * Local file storage implementation providing secure path traversal prevention,
 * strict validation, and structured directory organization for boutique invoices:
 * uploads/{ownerUserId}/invoices/{invoiceId}/
 */
@Service
public class LocalStorageService implements FileStorageService {

    private final StorageProperties properties;
    private final Path rootPath;

    public LocalStorageService(StorageProperties properties) {
        this.properties = properties;
        this.rootPath = Paths.get(properties.getUploadDir()).toAbsolutePath().normalize();
    }

    @Override
    public String storeInvoiceFile(UUID ownerUserId, UUID invoiceId, String originalFilename, InputStream inputStream, long size, String contentType) {
        if (ownerUserId == null || invoiceId == null) {
            throw new IllegalArgumentException("Owner User ID and Invoice ID must not be null");
        }

        validateFile(originalFilename, size, contentType);

        String sanitizedExtension = extractAndSanitizeExtension(originalFilename);
        String uniqueFilename = UUID.randomUUID() + (sanitizedExtension.isEmpty() ? "" : "." + sanitizedExtension);

        // Relative path according to AGENTS.md: {ownerUserId}/invoices/{invoiceId}/{uniqueFilename}
        String relativeFolder = ownerUserId + "/invoices/" + invoiceId;
        String relativeFilePath = relativeFolder + "/" + uniqueFilename;

        Path targetDir = rootPath.resolve(relativeFolder).normalize();
        validatePathTraversal(targetDir);

        try {
            Files.createDirectories(targetDir);
            Path targetFile = targetDir.resolve(uniqueFilename).normalize();
            validatePathTraversal(targetFile);

            // Never delete or overwrite silently
            if (Files.exists(targetFile)) {
                throw new IllegalStateException("Target file already exists: " + uniqueFilename);
            }

            Files.copy(inputStream, targetFile, StandardCopyOption.REPLACE_EXISTING);
            return relativeFilePath;
        } catch (IOException e) {
            throw new RuntimeException("Failed to store file: " + originalFilename, e);
        }
    }

    @Override
    public Path resolveSecurePath(String relativePath) {
        if (relativePath == null || relativePath.isBlank()) {
            throw new IllegalArgumentException("Relative path must not be empty");
        }
        Path resolved = rootPath.resolve(relativePath).normalize();
        validatePathTraversal(resolved);
        return resolved;
    }

    @Override
    public void validateFile(String originalFilename, long size, String contentType) {
        if (size <= 0) {
            throw new IllegalArgumentException("File cannot be empty");
        }
        if (size > properties.getMaxFileSize()) {
            throw new IllegalArgumentException("File size exceeds maximum allowed limit of " + properties.getMaxFileSize() + " bytes");
        }
        if (contentType == null || !properties.getAllowedContentTypes().contains(contentType.toLowerCase())) {
            throw new IllegalArgumentException("File content type '" + contentType + "' is not supported. Allowed: " + properties.getAllowedContentTypes());
        }
        if (originalFilename != null && (originalFilename.contains("..") || originalFilename.contains("/") || originalFilename.contains("\\"))) {
            throw new IllegalArgumentException("Invalid characters detected in filename: " + originalFilename);
        }
    }

    private void validatePathTraversal(Path path) {
        if (!path.startsWith(rootPath)) {
            throw new SecurityException("Potential path traversal attack detected: " + path);
        }
    }

    private String extractAndSanitizeExtension(String filename) {
        if (filename == null || !filename.contains(".")) {
            return "";
        }
        String ext = filename.substring(filename.lastIndexOf('.') + 1).toLowerCase();
        return ext.replaceAll("[^a-z0-9]", "");
    }
}
