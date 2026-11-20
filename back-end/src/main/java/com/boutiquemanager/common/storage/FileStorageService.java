package com.boutiquemanager.common.storage;

import java.io.InputStream;
import java.nio.file.Path;
import java.util.UUID;

/**
 * Contract for secure local file storage operations.
 * Enforces relative path storage, path traversal protection, and file validation.
 * Files are stored strictly under: uploads/{ownerUserId}/invoices/{invoiceId}/{uuid}.{ext}
 */
public interface FileStorageService {

    /**
     * Stores an invoice file under uploads/{ownerUserId}/invoices/{invoiceId}/{uuid}.{ext}
     *
     * @param ownerUserId      the authenticated boutique owner user identifier (UUID)
     * @param invoiceId        the invoice identifier (UUID)
     * @param originalFilename original name of the file
     * @param inputStream      file input stream
     * @param size             file size in bytes
     * @param contentType      MIME content type
     * @return relative storage path (e.g. {ownerUserId}/invoices/{invoiceId}/{uuid}.jpg)
     */
    String storeInvoiceFile(UUID ownerUserId, UUID invoiceId, String originalFilename, InputStream inputStream, long size, String contentType);

    /**
     * Resolves a relative path securely against the upload root directory,
     * protecting against path traversal attempts.
     *
     * @param relativePath relative file path
     * @return resolved absolute Path
     */
    Path resolveSecurePath(String relativePath);

    /**
     * Validates file size and content type according to security policies.
     *
     * @param originalFilename original name of the file
     * @param size             file size in bytes
     * @param contentType      MIME content type
     */
    void validateFile(String originalFilename, long size, String contentType);
}
