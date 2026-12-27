import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDividerModule } from '@angular/material/divider';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatOptionModule } from '@angular/material/core';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTabsModule } from '@angular/material/tabs';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatIconModule } from '@angular/material/icon';
import { RecruitmentApiService, JobPostingRequest, ResumeAnalysisRequest, CandidateMatchingRequest, InterviewPrepRequest, OfferLetterRequest } from '../../data-access/recruitment-api.service';

@Component({
  selector: 'app-recruitment',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    MatButtonModule,
    MatCardModule,
    MatDividerModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatOptionModule,
    MatProgressSpinnerModule,
    MatTabsModule,
    MatCheckboxModule,
    MatIconModule,
  ],
  templateUrl: './recruitment-page.component.html',
})
export class RecruitmentPage implements OnInit {
  activeTab = 'job-posting';

  // Job Posting
  jobPostingLoading = false;
  jobPostingError: string | null = null;
  jobPosting: any = {};

  // Resume Analysis
  resumeAnalysisLoading = false;
  resumeAnalysisError: string | null = null;
  resumeAnalysis: any = {};

  // Candidate Matching
  candidateMatchingLoading = false;
  candidateMatchingError: string | null = null;
  candidateMatching: any = {};
  candidateResumes: string[] = [];
  topK = 5;

  // Interview Prep
  interviewPrepLoading = false;
  interviewPrepError: string | null = null;
  interviewPrep: any = {
    job: {
      title: 'Senior .NET Developer',
      company: 'Acme Corp',
      description: 'Build scalable APIs with .NET Core',
      requiredSkills: ['C#', '.NET Core', 'SQL'],
      preferredSkills: ['Azure', 'Docker'],
      yearsOfExperience: 5,
      level: 'Senior',
      location: { city: '', state: '', country: 'United States', isRemote: false },
      compensation: { minSalary: null, maxSalary: null, currency: 'USD', includesBenefits: true, equity: '' },
      employmentType: 'Full-time',
      postedAt: null,
    },
    questionCount: 10,
  };

  // Offer Letter
  offerLetterLoading = false;
  offerLetterError: string | null = null;
  offerLetter: any = {
    candidateName: 'John Doe',
    job: {
      title: 'Senior .NET Developer',
      company: 'Acme Corp',
      description: 'Build scalable APIs',
      requiredSkills: ['C#', '.NET Core', 'SQL'],
      preferredSkills: ['Azure'],
      yearsOfExperience: 5,
      level: 'Senior',
      location: { city: '', state: '', country: 'United States', isRemote: false },
      compensation: { minSalary: null, maxSalary: null, currency: 'USD', includesBenefits: true, equity: '' },
      employmentType: 'Full-time',
      postedAt: null,
    },
    salary: '150000',
    equity: 'Not specified',
    benefits: 'Standard benefits package',
    startDate: 'To be determined',
  };

  private readonly recruitmentApi = inject(RecruitmentApiService);

  ngOnInit(): void {}

  // Job Posting Methods
  onJobPostingChange(event: Event) {
    const file = (event.target as HTMLInputElement).files?.[0];
    if (file) {
      this.jobPosting = {
        ...this.jobPosting,
        description: file.name,
      };
    }
  }

  optimizeJobPosting() {
    this.jobPostingLoading = true;
    this.jobPostingError = null;

    const request: JobPostingRequest = {
      roleName: 'Senior .NET Developer',
      company: 'Acme Corp',
      description: this.jobPosting.description || 'Build scalable APIs',
      requiredSkills: this.jobPosting.requiredSkills || ['C#', '.NET Core'],
      preferredSkills: this.jobPosting.preferredSkills || ['Azure'],
      yearsOfExperience: this.jobPosting.yearsOfExperience ? parseInt(this.jobPosting.yearsOfExperience, 10) : 5,
      level: this.jobPosting.level || 'Mid',
      location: this.jobPosting.location || 'Remote',
      isRemote: this.jobPosting.isRemote || true,
    };

    this.recruitmentApi.optimizeJobPosting(request).subscribe({
      next: (response: any) => {
        this.jobPosting = response;
        this.jobPostingLoading = false;
      },
      error: (err: any) => {
        console.error('Job posting optimization failed:', err);
        this.jobPostingError = 'Failed to optimize job posting. Please try again.';
        this.jobPostingLoading = false;
      },
    });
  }

  // Resume Analysis Methods
  analyzeResume() {
    this.resumeAnalysisLoading = true;
    this.resumeAnalysisError = null;

    const request: ResumeAnalysisRequest = {
      resumeText: this.resumeAnalysis.resumeText || '',
      jobDescription: this.resumeAnalysis.jobDescription,
    };

    this.recruitmentApi.analyzeResume(request).subscribe({
      next: (response: any) => {
        this.resumeAnalysis = response;
        this.resumeAnalysisLoading = false;
      },
      error: (err: any) => {
        console.error('Resume analysis failed:', err);
        this.resumeAnalysisError = 'Failed to analyze resume. Please try again.';
        this.resumeAnalysisLoading = false;
      },
    });
  }

  // Candidate Matching Methods
  addResume() {
    this.candidateResumes.push(`Resume ${this.candidateResumes.length + 1}`);
  }

  removeResume(index: number) {
    this.candidateResumes.splice(index, 1);
  }

  matchCandidates() {
    this.candidateMatchingLoading = true;
    this.candidateMatchingError = null;

    const request: CandidateMatchingRequest = {
      jobDescription: this.candidateMatching.jobDescription || 'Senior .NET developer role with React experience',
      candidateResumes: this.candidateResumes,
      topK: this.topK,
    };

    this.recruitmentApi.matchCandidates(request).subscribe({
      next: (response: any) => {
        this.candidateMatching = response;
        this.candidateMatchingLoading = false;
      },
      error: (err: any) => {
        console.error('Candidate matching failed:', err);
        this.candidateMatchingError = 'Failed to match candidates. Please try again.';
        this.candidateMatchingLoading = false;
      },
    });
  }

  // Interview Prep Methods
  generateInterviewQuestions() {
    this.interviewPrepLoading = true;
    this.interviewPrepError = null;

    const request: InterviewPrepRequest = {
      job: this.interviewPrep.job || {
        title: 'Senior .NET Developer',
        company: 'Acme Corp',
        description: 'Build scalable APIs with .NET Core',
        requiredSkills: ['C#', '.NET Core', 'SQL'],
        preferredSkills: ['Azure', 'Docker'],
        yearsOfExperience: 5,
        level: 'Senior',
        location: { city: '', state: '', country: 'United States', isRemote: false },
        compensation: { minSalary: null, maxSalary: null, currency: 'USD', includesBenefits: true, equity: '' },
        employmentType: 'Full-time',
        postedAt: null,
      },
      questionCount: this.interviewPrep.questionCount || 10,
    };

    this.recruitmentApi.generateInterviewQuestions(request).subscribe({
      next: (response: any) => {
        this.interviewPrep = response;
        this.interviewPrepLoading = false;
      },
      error: (err: any) => {
        console.error('Interview prep generation failed:', err);
        this.interviewPrepError = 'Failed to generate interview questions. Please try again.';
        this.interviewPrepLoading = false;
      },
    });
  }

  // Offer Letter Methods
  generateOfferLetter() {
    this.offerLetterLoading = true;
    this.offerLetterError = null;

    const request: OfferLetterRequest = {
      candidateName: this.offerLetter.candidateName || 'John Doe',
      job: this.offerLetter.job || {
        title: 'Senior .NET Developer',
        company: 'Acme Corp',
        description: 'Build scalable APIs',
        requiredSkills: ['C#', '.NET Core', 'SQL'],
        preferredSkills: ['Azure'],
        yearsOfExperience: 5,
        level: 'Senior',
        location: { city: '', state: '', country: 'United States', isRemote: false },
        compensation: { minSalary: null, maxSalary: null, currency: 'USD', includesBenefits: true, equity: '' },
        employmentType: 'Full-time',
        postedAt: null,
      },
      compensation: {
        salary: this.offerLetter.salary || '150000',
        equity: this.offerLetter.equity || 'Not specified',
        benefits: this.offerLetter.benefits || 'Standard benefits package',
        startDate: this.offerLetter.startDate || 'To be determined',
      },
    };

    this.recruitmentApi.generateOfferLetter(request).subscribe({
      next: (response: any) => {
        this.offerLetter = response;
        this.offerLetterLoading = false;
      },
      error: (err: any) => {
        console.error('Offer letter generation failed:', err);
        this.offerLetterError = 'Failed to generate offer letter. Please try again.';
        this.offerLetterLoading = false;
      },
    });
  }
}