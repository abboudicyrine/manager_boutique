package com.boutiquemanager.security;

import com.boutiquemanager.tenant.entity.Tenant;
import com.boutiquemanager.tenant.entity.TenantStatus;
import com.boutiquemanager.tenant.repository.TenantRepository;
import com.boutiquemanager.user.entity.User;
import com.boutiquemanager.user.entity.UserRole;
import com.boutiquemanager.user.entity.UserStatus;
import com.boutiquemanager.user.repository.UserRepository;
import jakarta.servlet.FilterChain;
import jakarta.servlet.ServletException;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import org.springframework.security.authentication.UsernamePasswordAuthenticationToken;
import org.springframework.security.core.context.SecurityContextHolder;
import org.springframework.security.web.authentication.WebAuthenticationDetailsSource;
import org.springframework.stereotype.Component;
import org.springframework.util.StringUtils;
import org.springframework.web.filter.OncePerRequestFilter;

import java.io.IOException;
import java.util.Optional;
import java.util.UUID;

@Component
public class JwtAuthenticationFilter extends OncePerRequestFilter {

    private final JwtTokenProvider jwtTokenProvider;
    private final UserRepository userRepository;
    private final TenantRepository tenantRepository;

    public JwtAuthenticationFilter(JwtTokenProvider jwtTokenProvider,
                                   UserRepository userRepository,
                                   TenantRepository tenantRepository) {
        this.jwtTokenProvider = jwtTokenProvider;
        this.userRepository = userRepository;
        this.tenantRepository = tenantRepository;
    }

    @Override
    protected void doFilterInternal(HttpServletRequest request,
                                    HttpServletResponse response,
                                    FilterChain filterChain) throws ServletException, IOException {
        String token = resolveToken(request);

        try {
            if (StringUtils.hasText(token) && jwtTokenProvider.validateToken(token)) {
                UUID userId = jwtTokenProvider.getUserIdFromToken(token);
                Optional<User> userOptional = userRepository.findById(userId);

                if (userOptional.isPresent()) {
                    User user = userOptional.get();
                    String tokenEmail = jwtTokenProvider.getEmailFromToken(token);

                    if (user.getStatus() == UserStatus.ACTIVE && user.getEmail().equalsIgnoreCase(tokenEmail)) {
                        boolean authenticated = false;
                        TenantStatus tenantStatus = null;
                        UUID tokenTenantId = jwtTokenProvider.getTenantIdFromToken(token);

                        if (user.getRole() == UserRole.SUPER_ADMIN) {
                            // SUPER_ADMIN must have tenantId = null and independent authentication
                            if (user.getTenantId() == null && tokenTenantId == null) {
                                authenticated = true;
                            }
                        } else if (user.getRole() == UserRole.ADMIN_BOUTIQUE) {
                            // ADMIN_BOUTIQUE: resolve tenant live from database to invalidate suspended/archived boutiques immediately
                            // And verify that the JWT tenantId claim matches the user's current database association
                            if (user.getTenantId() != null && user.getTenantId().equals(tokenTenantId)) {
                                Optional<Tenant> tenantOpt = tenantRepository.findById(user.getTenantId());
                                if (tenantOpt.isPresent()) {
                                    Tenant tenant = tenantOpt.get();
                                    if (tenant.getStatut() == TenantStatus.ACTIVE) {
                                        authenticated = true;
                                        tenantStatus = tenant.getStatut();
                                        TenantContext.setTenantId(user.getTenantId());
                                    }
                                }
                            }
                        }

                        if (authenticated) {
                            UserPrincipal principal = new UserPrincipal(user, tenantStatus);
                            UsernamePasswordAuthenticationToken authentication =
                                    new UsernamePasswordAuthenticationToken(principal, null, principal.getAuthorities());
                            authentication.setDetails(new WebAuthenticationDetailsSource().buildDetails(request));
                            SecurityContextHolder.getContext().setAuthentication(authentication);
                        } else {
                            SecurityContextHolder.clearContext();
                            TenantContext.clear();
                        }
                    } else {
                        SecurityContextHolder.clearContext();
                        TenantContext.clear();
                    }
                }
            }

            filterChain.doFilter(request, response);
        } finally {
            // Always clean up thread-local state to avoid connection/thread pool pollution
            TenantContext.clear();
        }
    }

    private String resolveToken(HttpServletRequest request) {
        String bearerToken = request.getHeader("Authorization");
        if (StringUtils.hasText(bearerToken) && bearerToken.startsWith("Bearer ")) {
            return bearerToken.substring(7);
        }
        return null;
    }
}
