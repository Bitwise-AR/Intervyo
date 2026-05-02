import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { AdminService, AdminUser } from '../../core/services/admin.service';

@Component({
  selector: 'app-user-list',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './user-list.component.html',
  styleUrls: ['./user-list.component.css']
})
export class UserListComponent implements OnInit {
  adminService = inject(AdminService);
  
  users: AdminUser[] = [];
  filteredUsers: AdminUser[] = [];
  loading = true;
  error = '';
  searchTerm = '';
  workingUserId = '';

  ngOnInit() {
    this.loadUsers();
  }

  loadUsers() {
    this.loading = true;
    this.error = '';

    this.adminService.getUsers().subscribe({
      next: data => {
        this.users = data;
        this.applyFilter();
        this.loading = false;
      },
      error: () => {
        this.error = 'Users could not be loaded. Please make sure the Identity service is running.';
        this.loading = false;
      }
    });
  }

  applyFilter() {
    const term = this.searchTerm.trim().toLowerCase();
    this.filteredUsers = term
      ? this.users.filter(user =>
          user.fullName.toLowerCase().includes(term) ||
          user.email.toLowerCase().includes(term) ||
          user.role.toLowerCase().includes(term) ||
          user.status.toLowerCase().includes(term)
        )
      : [...this.users];
  }

  deactivate(user: AdminUser) {
    if (!confirm(`Deactivate ${user.fullName}? They will no longer be able to log in.`)) {
      return;
    }

    this.runUserAction(user.id, () => this.adminService.deactivateUser(user.id), 'User deactivated', `${user.fullName || user.email} was deactivated.`);
  }

  activate(user: AdminUser) {
    if (!confirm(`Reactivate ${user.fullName}? They will be able to log in again.`)) {
      return;
    }

    this.runUserAction(user.id, () => this.adminService.activateUser(user.id), 'User activated', `${user.fullName || user.email} was reactivated.`);
  }

  promote(user: AdminUser) {
    if (!confirm(`Promote ${user.fullName} to admin?`)) {
      return;
    }

    this.runUserAction(user.id, () => this.adminService.promoteUser(user.id), 'User promoted to admin', `${user.fullName || user.email} now has admin access.`);
  }

  remove(user: AdminUser) {
    if (!confirm(`Permanently delete ${user.fullName}? This removes the user from the database.`)) {
      return;
    }

    this.runUserAction(user.id, () => this.adminService.deleteUser(user.id), 'User deleted', `${user.fullName || user.email} was deleted.`);
  }

  isAdmin(user: AdminUser) {
    return user.role === 'Admin' || user.roles?.includes('Admin');
  }

  private runUserAction(userId: string, action: () => any, activityTitle: string, activityDescription: string) {
    this.workingUserId = userId;
    action().subscribe({
      next: () => {
        this.recordAdminActivity(activityTitle, activityDescription, 'user');
        this.workingUserId = '';
        this.loadUsers();
      },
      error: () => {
        this.error = 'That user action failed. Please try again.';
        this.workingUserId = '';
      }
    });
  }

  trackByUserId(_: number, user: AdminUser) {
    return user.id;
  }

  private recordAdminActivity(title: string, description: string, type: string) {
    const key = 'adminActivityLog';
    const current = JSON.parse(localStorage.getItem(key) || '[]');
    localStorage.setItem(key, JSON.stringify([
      { id: `${Date.now()}-${Math.random()}`, title, description, type, timestamp: new Date().toISOString() },
      ...current
    ].slice(0, 50)));
  }
}
