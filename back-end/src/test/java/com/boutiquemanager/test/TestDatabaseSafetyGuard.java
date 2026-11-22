package com.boutiquemanager.test;

import com.zaxxer.hikari.HikariDataSource;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.beans.BeansException;
import org.springframework.beans.factory.config.BeanPostProcessor;
import org.springframework.context.ApplicationContextInitializer;
import org.springframework.context.ConfigurableApplicationContext;
import org.springframework.core.env.Environment;
import org.springframework.stereotype.Component;

import javax.sql.DataSource;

/**
 * Fail-fast safety guard preventing any test execution against the development database.
 * Rejects any configuration or DataSource targeting 'boutique_manager_db' (dev database).
 * Tests must connect strictly to 'boutique_manager_test_db'.
 */
@Component
public class TestDatabaseSafetyGuard implements ApplicationContextInitializer<ConfigurableApplicationContext>, BeanPostProcessor {

    private static final Logger log = LoggerFactory.getLogger(TestDatabaseSafetyGuard.class);
    public static final String DEV_DB_NAME = "boutique_manager_db";
    public static final String TEST_DB_NAME = "boutique_manager_test_db";

    @Override
    public void initialize(ConfigurableApplicationContext applicationContext) {
        Environment env = applicationContext.getEnvironment();
        String datasourceUrl = env.getProperty("spring.datasource.url");
        if (datasourceUrl != null) {
            validateUrl(datasourceUrl);
            log.info("TestDatabaseSafetyGuard: Verified environment datasource URL [{}]", datasourceUrl);
        }
    }

    @Override
    public Object postProcessAfterInitialization(Object bean, String beanName) throws BeansException {
        if (bean instanceof DataSource dataSource) {
            validateDataSource(dataSource);
        }
        return bean;
    }

    private void validateDataSource(DataSource dataSource) {
        if (dataSource instanceof HikariDataSource hikari) {
            String jdbcUrl = hikari.getJdbcUrl();
            validateUrl(jdbcUrl);
            log.info("TestDatabaseSafetyGuard: Verified HikariDataSource JDBC URL [{}]", jdbcUrl);
        }
    }

    /**
     * Validates that the JDBC URL does not point to the development database.
     * Throws IllegalStateException if the development database is detected.
     */
    public static void validateUrl(String url) {
        if (url == null || url.isBlank()) {
            return;
        }

        String normalized = url.trim().toLowerCase();

        // Check if URL contains the development database name and is not explicitly a test database
        if (normalized.contains("/" + DEV_DB_NAME) && !normalized.contains("test")) {
            String errorMsg = String.format(
                    "CRITICAL SAFETY VIOLATION: Test suite attempted to connect to the development database [%s]. " +
                    "Tests must connect strictly to '%s'. Aborting execution to protect development data.",
                    url, TEST_DB_NAME
            );
            log.error(errorMsg);
            throw new IllegalStateException(errorMsg);
        }
    }
}
