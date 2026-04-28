import { defineStore } from 'pinia';
import { Session } from '/@/utils/storage';

/**
 * TagsView 路由列表
 * @methods setTagsViewRoutes 设置 TagsView 路由列表
 * @methods setCurrenFullscreen 设置开启/关闭全屏时的 boolean 状态
 */
export const useTagsViewRoutes = defineStore('tagsViewRoutes', {
	state: (): TagsViewRoutesState => ({
		tagsViewRoutes: [],
		isTagsViewCurrenFull: false,
	}),
	actions: {
		async setTagsViewRoutes(data: Array<string>) {
			this.tagsViewRoutes = data;
		},
		updateTagsViewTitle(path: string, title: string, params?: any) {
			// 先尝试精确匹配（路径+参数）
			if (params) {
				const route = this.tagsViewRoutes.find((r: any) => {
					if (r.path !== path) return false;
					if (r.params) {
						return r.params.id === params.id;
					}
					return false;
				});
				if (route && route.meta) {
					route.meta.title = title;
					return;
				}
			}
			// 降级为路径匹配
			const route = this.tagsViewRoutes.find((r: any) => r.path === path);
			if (route && route.meta) {
				route.meta.title = title;
			}
		},
		setCurrenFullscreen(bool: Boolean) {
			Session.set('isTagsViewCurrenFull', bool);
			this.isTagsViewCurrenFull = bool;
		},
	},
});
