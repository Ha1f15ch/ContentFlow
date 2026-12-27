<template>
  <section class="comments-card">
    <div class="comments-body">
      <div v-if="loading" class="comments-state">
        Загрузка комментариев...
      </div>

      <div v-else-if="error" class="comments-state comments-error">
        {{ error }}
      </div>

      <template v-else>
        <div v-if="isAuthenticated" class="comment-editor">
          <label class="comment-editor-label" for="new-comment">
            Добавить комментарий
          </label>

          <MentionTextarea
            id="new-comment"
            v-model="newCommentText"
            textarea-class="comment-textarea"
            :post-id="postId"
            :rows="4"
            :maxlength="2000"
            placeholder="Напишите комментарий... Можно упомянуть участника обсуждения через @"
          />

          <div v-if="hasCommentText" class="comment-actions">
            <button
              class="comment-btn comment-btn-primary"
              :disabled="submitting"
              @click="submitComment"
            >
              {{ submitting ? "Отправка..." : "Отправить" }}
            </button>

            <button
              class="comment-btn comment-btn-secondary"
              :disabled="submitting"
              @click="clearComment"
            >
              Очистить
            </button>
          </div>
        </div>

        <div v-else class="auth-hint">
          Войдите, чтобы оставлять комментарии.
        </div>

        <div v-if="comments.length === 0" class="comments-empty">
          Комментариев пока нет.
        </div>

        <div v-else class="comments-list">
          <CommentThreadItemComponent
            v-for="comment in comments"
            :key="comment.id"
            :comment="comment"
            :depth="0"
            :is-authenticated="isAuthenticated"
            :pending-comment-id="pendingReactionCommentId"
            :submitting-reply-to-id="submittingReplyToId"
            :highlighted-comment-id="highlightedCommentId"
            :post-id="postId"
            @set-reaction="setCommentReaction"
            @remove-reaction="removeCommentReaction"
            @request-auth="openLoginModal"
            @submit-reply="submitReply"
          />
        </div>
      </template>
    </div>
  </section>
</template>

<script setup>
import { computed, nextTick, ref, watch, onMounted } from "vue";
import { commentService } from "@/features/comments/api/commentService";
import { reactionService } from "@/features/reactions/api/reactionService";
import { useModalStore } from "@/shared/stores/modalStore";
import CommentThreadItemComponent from "@/features/comments/components/CommentThreadItem.vue";
import MentionTextarea from "@/features/comments/components/MentionTextarea.vue";

const props = defineProps({
  postId: { type: Number, required: true },
  isAuthenticated: { type: Boolean, default: false },
  initialCount: { type: Number, default: 0 },
  targetCommentId: { type: Number, default: null },
});

const comments = ref([]);
const loaded = ref(false);
const loading = ref(false);
const submitting = ref(false);
const error = ref("");
const newCommentText = ref("");
const pendingReactionCommentId = ref(null);
const submittingReplyToId = ref(null);
const highlightedCommentId = ref(null);
const modalStore = useModalStore();

const hasCommentText = computed(() => newCommentText.value.trim().length > 0);

function normalizeComments(items) {
  return [...(items ?? [])].sort((a, b) => {
    const first = new Date(b.createdAt ?? b.createdAtUtc ?? 0).getTime();
    const second = new Date(a.createdAt ?? a.createdAtUtc ?? 0).getTime();
    return first - second;
  });
}

async function loadComments({ silent = false } = {}) {
  if (!props.postId) return;

  if (!silent) {
    loading.value = true;
    error.value = "";
  }

  try {
    const response = await commentService.getComments(props.postId);
    comments.value = normalizeComments(response.data);
    loaded.value = true;
  } catch (e) {
    console.error("Ошибка загрузки комментариев", e);
    if (!silent) {
      error.value =
        e?.response?.data?.message || "Не удалось загрузить комментарии.";
    }
  } finally {
    if (!silent) {
      loading.value = false;
    }
  }

  if (!silent) {
    await scrollToTargetComment();
  }
}

async function refreshComments() {
  await loadComments({ silent: true });
}

defineExpose({ refreshComments });

async function scrollToTargetComment() {
  if (!props.targetCommentId) return;

  highlightedCommentId.value = props.targetCommentId;
  await nextTick();

  const target = document.getElementById(`comment-${props.targetCommentId}`);
  if (!target) return;

  target.scrollIntoView({ behavior: "smooth", block: "center" });
}

onMounted(() => {
  loadComments();
});

function clearComment() {
  newCommentText.value = "";
}

async function submitComment() {
  const content = newCommentText.value.trim();
  if (!content) return;

  submitting.value = true;
  error.value = "";

  try {
    await commentService.createComment(props.postId, {
      content,
      parentCommentId: null,
    });

    const optimisticComment = {
      id: `tmp-${Date.now()}`,
      content,
      createdAt: new Date().toISOString(),
      userName: "Вы",
      comments: [],
      isDeleted: false,
      likesCount: 0,
      dislikesCount: 0,
      currentUserReaction: null,
    };

    comments.value = [optimisticComment, ...comments.value];
    newCommentText.value = "";

    await loadComments();
  } catch (e) {
    console.error("Ошибка отправки комментария", e);
    error.value =
      e?.response?.data?.message || "Не удалось отправить комментарий.";
  } finally {
    submitting.value = false;
  }
}

function openLoginModal() {
  modalStore.openLoginModal();
}

function updateCommentReaction(items, result) {
  return items.map((comment) => {
    if (comment.id === result.entityId) {
      return {
        ...comment,
        likesCount: result.likesCount,
        dislikesCount: result.dislikesCount,
        currentUserReaction: result.currentUserReaction,
      };
    }

    if (comment.comments?.length) {
      return {
        ...comment,
        comments: updateCommentReaction(comment.comments, result),
      };
    }

    return comment;
  });
}

async function submitReply({ parentCommentId, content }) {
  if (!content || submittingReplyToId.value) return;

  submittingReplyToId.value = parentCommentId;
  error.value = "";

  try {
    await commentService.createComment(props.postId, {
      content,
      parentCommentId,
    });

    await loadComments();
  } catch (e) {
    console.error("Ошибка отправки ответа", e);
    error.value =
      e?.response?.data?.message || "Не удалось отправить ответ на комментарий.";
  } finally {
    submittingReplyToId.value = null;
  }
}

async function setCommentReaction({ commentId, reactionType }) {
  if (pendingReactionCommentId.value) return;

  pendingReactionCommentId.value = commentId;
  try {
    const response = await reactionService.setCommentReaction(commentId, reactionType);
    comments.value = updateCommentReaction(comments.value, response.data);
  } finally {
    pendingReactionCommentId.value = null;
  }
}

async function removeCommentReaction(commentId) {
  if (pendingReactionCommentId.value) return;

  pendingReactionCommentId.value = commentId;
  try {
    const response = await reactionService.removeCommentReaction(commentId);
    comments.value = updateCommentReaction(comments.value, response.data);
  } finally {
    pendingReactionCommentId.value = null;
  }
}

watch(
  () => [props.postId, props.targetCommentId],
  () => {
    comments.value = [];
    loaded.value = false;
    loading.value = false;
    submitting.value = false;
    submittingReplyToId.value = null;
    highlightedCommentId.value = null;
    error.value = "";
    newCommentText.value = "";
    loadComments();
  }
);
</script>

<style scoped>
.comments-card {
  width: 100%;
  max-width: 100%;
  min-width: 0;
  background: var(--card-bg);
  border: 1px solid var(--border-color);
  border-radius: 18px;
  padding: 1rem 1.1rem;
  box-sizing: border-box;
  overflow-x: hidden;
}

.comments-body {
  display: flex;
  flex-direction: column;
  gap: 1rem;
  width: 100%;
}

.comments-state {
  padding: 1rem 0.25rem;
  color: var(--text-secondary);
}

.comments-error {
  color: #ff6b6b;
}

.comment-editor {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  padding: 1rem;
  border: 1px solid var(--border-color);
  border-radius: 14px;
  background: var(--bg-secondary);
}

.comment-editor-label {
  color: var(--text-primary);
  font-weight: 600;
}

:deep(.comment-textarea) {
  width: 100%;
  min-height: 110px;
  resize: vertical;
  border-radius: 12px;
  border: 1px solid var(--border-color);
  background: var(--bg-primary);
  color: var(--text-primary);
  padding: 0.85rem 0.95rem;
  font: inherit;
  outline: none;
  transition: border-color 0.2s, box-shadow 0.2s;
}

:deep(.comment-textarea:focus) {
  border-color: var(--btn-primary-bg);
  box-shadow: 0 0 0 3px rgba(0, 123, 255, 0.12);
}

.comment-actions {
  display: flex;
  gap: 0.75rem;
  flex-wrap: wrap;
}

.comment-btn {
  border: none;
  border-radius: 10px;
  padding: 0.65rem 1rem;
  cursor: pointer;
  font-weight: 600;
  transition: transform 0.2s, opacity 0.2s;
}

.comment-btn:hover:not(:disabled) {
  transform: translateY(-1px);
}

.comment-btn:disabled {
  opacity: 0.65;
  cursor: not-allowed;
}

.comment-btn-primary {
  background: var(--btn-primary-bg);
  color: white;
}

.comment-btn-secondary {
  background: transparent;
  color: var(--text-primary);
  border: 1px solid var(--border-color);
}

.comments-empty {
  color: var(--text-secondary);
  padding: 0.4rem 0.2rem;
}

.comments-list {
  display: flex;
  flex-direction: column;
  gap: 0.85rem;
  width: 100%;
  max-width: 100%;
  min-width: 0;
}

.auth-hint {
  color: var(--text-secondary);
}
</style>