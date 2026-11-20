package com.boutiquemanager.common.storage;

import lombok.Getter;
import lombok.Setter;
import org.springframework.boot.context.properties.ConfigurationProperties;
import org.springframework.context.annotation.Configuration;

import java.util.List;

/**
 * Storage configuration properties for local boutique manager file uploads.
 */
@Getter
@Setter
@Configuration
@ConfigurationProperties(prefix = "app.storage")
public class StorageProperties {

    /**
     * Base directory path for uploads, default: ../uploads
     */
    private String uploadDir = "../uploads";

    /**
     * Maximum file size in bytes (default 10 MB).
     */
    private long maxFileSize = 10 * 1024 * 1024L;

    /**
     * Allowed MIME types for uploaded documents and photos.
     */
    private List<String> allowedContentTypes = List.of(
            "image/jpeg",
            "image/png",
            "image/webp",
            "application/pdf"
    );
}
