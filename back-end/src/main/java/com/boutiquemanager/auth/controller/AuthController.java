package com.boutiquemanager.auth.controller;

import com.boutiquemanager.auth.dto.LoginRequest;
import com.boutiquemanager.auth.dto.LoginResponse;
import com.boutiquemanager.auth.dto.UserMeResponse;
import com.boutiquemanager.auth.service.AuthService;
import com.boutiquemanager.security.UserPrincipal;
import jakarta.validation.Valid;
import org.springframework.http.ResponseEntity;
import org.springframework.security.core.annotation.AuthenticationPrincipal;
import org.springframework.web.bind.annotation.*;

@RestController
@RequestMapping("/api/auth")
public class AuthController {

    private final AuthService authService;

    public AuthController(AuthService authService) {
        this.authService = authService;
    }

    @PostMapping("/login")
    public ResponseEntity<LoginResponse> login(@Valid @RequestBody LoginRequest request) {
        LoginResponse response = authService.login(request);
        return ResponseEntity.ok(response);
    }

    @GetMapping("/me")
    public ResponseEntity<UserMeResponse> me(@AuthenticationPrincipal UserPrincipal principal) {
        UserMeResponse response = authService.getCurrentUser(principal.getId());
        return ResponseEntity.ok(response);
    }
}
